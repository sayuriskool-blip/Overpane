using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Extensions.Logging;
using Overpane.App.Shell.Hotkeys;
using Overpane.Core.ChatGlass;
using Overpane.Core.Hotkeys;
using Overpane.Core.Settings;
using Overpane.Platform.Windows;

namespace Overpane.App.Features.ChatGlass;

/// <summary>
/// Owns the ChatGPT Glass window: shows, hides and restores it, routes its hotkeys and menu commands, persists its
/// settings and placement, and feeds it the user stylesheet (special build, docs/special/chatgpt-glass.md).
/// Must be created and used on the UI thread.
/// </summary>
internal sealed class ChatGlassController : IDisposable
{
    /// <summary>Largest user stylesheet that is loaded (CGG-012).</summary>
    private const long MaxUserCssBytes = 256 * 1024;

    private const string UserCssTemplate =
        """
        /* RRStudio: custom style (glass.user.css)

           Rules in this file are added after the built-in glass style while glass is on, and apply as soon as the
           file is saved. Use !important to override the built-in rules. Examples:

           Hide the left sidebar's text while glass is on:
             nav { visibility: hidden !important; }

           Give your own messages a faint backdrop:
             [data-message-author-role="user"] { background: rgba(0, 0, 0, 0.35) !important; border-radius: 12px; }
        */

        """;

    private readonly AppHost _host;
    private readonly ILogger _logger;
    private readonly DispatcherTimer _userCssDebounce;
    private ChatGlassWindow? _window;
    private FileSystemWatcher? _userCssWatcher;
    private bool _hideHintShown;

    public ChatGlassController(AppHost host)
    {
        _host = host;
        _logger = host.LoggerFactory.CreateLogger<ChatGlassController>();
        _userCssDebounce = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        _userCssDebounce.Tick += (_, _) =>
        {
            _userCssDebounce.Stop();
            _window?.SetUserCss(ReadUserCss());
        };
    }

    /// <summary>True while the window is shown (not hidden to the tray); a minimized window counts as shown.</summary>
    public bool IsWindowVisible => _window?.IsVisible == true;

    /// <summary>Creates and shows the window, and starts listening for hotkeys, settings and stylesheet changes.</summary>
    public void Start()
    {
        _window = new ChatGlassWindow(this, _host.Settings.Current, ReadUserCss(), _host.Paths, _host.LoggerFactory.CreateLogger<ChatGlassWindow>());
        _host.Settings.Changed += OnSettingsChanged;
        _host.Hotkeys.HotkeyPressed += OnHotkeyPressed;
        StartUserCssWatcher();
        _window.Show();
        _logger.LogInformation("ChatGPT Glass window shown (glass {State})", _host.Settings.Current.ChatGlass.GlassEnabled ? "on" : "off");
    }

    /// <summary>Changes the ChatGPT Glass settings; they persist and apply live.</summary>
    public void Update(Action<ChatGlassSettings> mutate) => _host.Settings.Update(settings => mutate(settings.ChatGlass));

    /// <summary>Turns glass on or off (CGG-004).</summary>
    public void ToggleGlass()
    {
        Update(chat => chat.GlassEnabled = !chat.GlassEnabled);
        _logger.LogInformation("Glass turned {State}", _host.Settings.Current.ChatGlass.GlassEnabled ? "on" : "off");
    }

    /// <summary>Shows the window (restoring it if minimized) and brings it to the front.</summary>
    public void ShowWindow()
    {
        if (_window is null)
        {
            return;
        }

        _window.Show();
        if (_window.WindowState == WindowState.Minimized)
        {
            _window.WindowState = WindowState.Normal;
        }

        _window.Activate();
    }

    /// <summary>
    /// CGG-005: shows the window, or hides it when it is already the active window. A visible window behind others is
    /// brought forward rather than hidden.
    /// </summary>
    public void ToggleWindow()
    {
        if (_window is { IsVisible: true, IsActive: true } && _window.WindowState != WindowState.Minimized)
        {
            HideWindow();
        }
        else
        {
            ShowWindow();
        }
    }

    /// <summary>Hides the window to the tray, remembering its placement. The first hide of a run explains how to return.</summary>
    public void HideWindow()
    {
        if (_window is null || !_window.IsVisible)
        {
            return;
        }

        SavePlacement();
        _window.Hide();
        if (!_hideHintShown)
        {
            _hideHintShown = true;
            var chord = _host.Settings.Current.Hotkeys.ToggleChatGlassWindow;
            var how = chord.IsNone ? "Click the tray icon" : $"Press {chord} or click the tray icon";
            _host.ShowNotification($"{ChatGlassBranding.ProductName} is still running", $"{how} to bring it back. Exit is in the tray menu.");
        }
    }

    public void Reload() => _window?.Reload();

    public void GoHome() => _window?.GoHome();

    public void OpenCurrentPageInBrowser() => OpenInBrowser(_window?.CurrentChatGptAddress ?? ChatGlassNavigation.Home);

    public void ShowSettings() => _host.ShowSettings();

    public void ExitApp() => _host.Exit();

    /// <summary>
    /// Opens a web or mail address with the user's default handler. Only http, https and mailto ever reach the shell
    /// (CGG-011); anything else is refused.
    /// </summary>
    public void OpenInBrowser(Uri address)
    {
        if (address.Scheme != Uri.UriSchemeHttps && address.Scheme != Uri.UriSchemeHttp && address.Scheme != Uri.UriSchemeMailto)
        {
            _logger.LogWarning("Refused to open a {Scheme}: address outside the app", address.Scheme);
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo(address.AbsoluteUri) { UseShellExecute = true })?.Dispose();
            _logger.LogInformation("Opened a link to {Host} in the default browser", address.Host);
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            _logger.LogWarning(ex, "Could not open a link to {Host}", address.Host);
        }
    }

    /// <summary>Opens glass.user.css in Notepad, creating it with instructions first (CGG-012).</summary>
    public void EditUserStyleSheet()
    {
        var path = _host.Paths.UserStyleSheetFile;
        try
        {
            if (!File.Exists(path))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllText(path, UserCssTemplate);
            }

            Process.Start(new ProcessStartInfo("notepad.exe", $"\"{path}\"") { UseShellExecute = false })?.Dispose();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or Win32Exception)
        {
            _logger.LogWarning(ex, "Could not open the custom style file {Path}", path);
            _host.ShowNotification("Custom style", $"Could not open {path}: {ex.Message}");
        }
    }

    /// <summary>Persists the window placement; called on hide and before exit (CGG-010).</summary>
    public void SavePlacement()
    {
        var hwnd = _window?.Handle ?? 0;
        if (hwnd == 0 || !OwnWindowComposition.TryGetPlacement(hwnd, out var bounds, out var maximized))
        {
            return;
        }

        var placement = new ChatGlassPlacement
        {
            Left = bounds.Left,
            Top = bounds.Top,
            Width = bounds.Width,
            Height = bounds.Height,
            Maximized = maximized,
        };
        if (!placement.IsPlausible)
        {
            return;
        }

        var current = _host.Settings.Current.ChatGlass.Placement;
        if (current is not null && current.Left == placement.Left && current.Top == placement.Top &&
            current.Width == placement.Width && current.Height == placement.Height && current.Maximized == placement.Maximized)
        {
            return;
        }

        Update(chat => chat.Placement = placement);
    }

    public void Dispose()
    {
        _host.Settings.Changed -= OnSettingsChanged;
        _host.Hotkeys.HotkeyPressed -= OnHotkeyPressed;
        _userCssDebounce.Stop();
        _userCssWatcher?.Dispose();
        _userCssWatcher = null;
        _window?.CloseForExit();
        _window = null;
    }

    private void OnSettingsChanged(object? sender, SettingsChangedEventArgs e)
    {
        if (_window is null)
        {
            return;
        }

        if (_window.Dispatcher.CheckAccess())
        {
            _window.ApplySettings(e.Current);
        }
        else
        {
            _window.Dispatcher.InvokeAsync(() => _window?.ApplySettings(_host.Settings.Current));
        }
    }

    private void OnHotkeyPressed(object? sender, HotkeyPressedEventArgs e)
    {
        switch (e.Action)
        {
            case HotkeyAction.ToggleGlass:
                // Toggling an invisible window would do nothing visible, so bring a hidden one back first.
                if (_window is { IsVisible: false } || _window?.WindowState == WindowState.Minimized)
                {
                    ShowWindow();
                }

                ToggleGlass();
                break;

            case HotkeyAction.ToggleChatGlassWindow:
                ToggleWindow();
                break;
        }
    }

    private string? ReadUserCss()
    {
        var path = _host.Paths.UserStyleSheetFile;
        try
        {
            var file = new FileInfo(path);
            if (!file.Exists)
            {
                return null;
            }

            if (file.Length > MaxUserCssBytes)
            {
                _logger.LogWarning("Ignoring {Path}: larger than {Max} bytes", path, MaxUserCssBytes);
                return null;
            }

            return File.ReadAllText(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Often the editor still holds the file; the watcher fires again when it is released.
            _logger.LogDebug(ex, "Could not read {Path}", path);
            return null;
        }
    }

    private void StartUserCssWatcher()
    {
        var path = _host.Paths.UserStyleSheetFile;
        try
        {
            var directory = Path.GetDirectoryName(path)!;
            Directory.CreateDirectory(directory);
            _userCssWatcher = new FileSystemWatcher(directory, Path.GetFileName(path))
            {
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.Size | NotifyFilters.CreationTime,
            };
            FileSystemEventHandler changed = (_, _) => _window?.Dispatcher.BeginInvoke(RestartUserCssDebounce);
            _userCssWatcher.Changed += changed;
            _userCssWatcher.Created += changed;
            _userCssWatcher.Deleted += changed;
            _userCssWatcher.Renamed += (_, _) => _window?.Dispatcher.BeginInvoke(RestartUserCssDebounce);
            _userCssWatcher.EnableRaisingEvents = true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            _logger.LogWarning(ex, "Custom style changes will not be picked up live");
        }
    }

    private void RestartUserCssDebounce()
    {
        _userCssDebounce.Stop();
        _userCssDebounce.Start();
    }
}
