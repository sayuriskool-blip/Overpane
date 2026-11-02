using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Microsoft.Extensions.Logging;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using Overpane.Core.ChatGlass;
using Overpane.Core.Geometry;
using Overpane.Core.Settings;
using Overpane.Core.Startup;
using Overpane.Platform.Windows;

namespace Overpane.App.Features.ChatGlass;

/// <summary>
/// The ChatGPT Glass window (CGG-001): chatgpt.com in a WebView2 whose page backgrounds can be made transparent, on a
/// window whose client area DWM composes with per-pixel alpha. The page is real web content, so typing, scrolling,
/// clicking, IME, accessibility and sign-in are all native. Application-level behavior (settings, hotkeys, hide and
/// exit) lives in <see cref="ChatGlassController"/>.
/// </summary>
internal sealed partial class ChatGlassWindow : Window
{
    private const string PinGlyph = "\uE718";
    private const string PinnedGlyph = "\uE841";

    // CGG-016: how often the pointer is checked against the caption strip, and how fast its buttons fade.
    private static readonly TimeSpan CaptionHoverPollInterval = TimeSpan.FromMilliseconds(50);
    private static readonly Duration CaptionFadeIn = new(TimeSpan.FromMilliseconds(90));
    private static readonly Duration CaptionFadeOut = new(TimeSpan.FromMilliseconds(220));

    private static readonly SolidColorBrush FrameBrush = Freeze(new SolidColorBrush(Color.FromRgb(0x1C, 0x1C, 0x1C)));
    private static readonly Uri WebViewRuntimeDownload = new("https://developer.microsoft.com/microsoft-edge/webview2/");

    private readonly ChatGlassController _controller;
    private readonly AppPaths _paths;
    private readonly ILogger _logger;
    private readonly List<CoreWebView2Frame> _frames = [];
    private readonly DispatcherTimer _captionHover;
    private OverpaneSettings _settings;
    private string? _userCss;
    private CoreWebView2Environment? _environment;
    private WebView2? _web;
    private string? _installScriptId;
    private GlassPageState? _desiredPageState;
    private GlassPageState? _appliedPageState;
    private bool _pageSyncRunning;
    private bool _creatingWebView;
    private bool _allowClose;
    private Action? _statusAction;
    private bool _captionShown;
    private bool _menuOpen;

    public ChatGlassWindow(ChatGlassController controller, OverpaneSettings settings, string? userCss, AppPaths paths, ILogger logger)
    {
        _controller = controller;
        _settings = settings;
        _userCss = userCss;
        _paths = paths;
        _logger = logger;
        InitializeComponent();
        Title = ChatGlassBranding.ProductName; // CGG-018

        // The caption strip is a non-client drag area, where WPF gets no mouse-enter/leave events, so its hover state
        // is polled while the window is visible (CGG-016).
        _captionHover = new DispatcherTimer(DispatcherPriority.Input) { Interval = CaptionHoverPollInterval };
        _captionHover.Tick += (_, _) => UpdateCaptionVisibility();
        IsVisibleChanged += (_, _) =>
        {
            if (IsVisible)
            {
                _captionHover.Start();
            }
            else
            {
                _captionHover.Stop();
                SetCaptionShown(false);
            }
        };

        ApplySettings(settings);
        Loaded += async (_, _) => await CreateWebViewAsync();
        StateChanged += (_, _) => UpdateMaximizedLayout();
        Activated += (_, _) => _web?.Focus();
        Closing += OnClosing;
        Closed += (_, _) =>
        {
            _captionHover.Stop();
            DisposeWebView();
        };
    }

    /// <summary>The window handle, or 0 before the window was first shown.</summary>
    public nint Handle => new WindowInteropHelper(this).Handle;

    /// <summary>Applies live settings: glass on/off, tint, halo, theme, keep-on-top, zoom (CGG-002…CGG-010).</summary>
    public void ApplySettings(OverpaneSettings settings)
    {
        _settings = settings;
        var chat = settings.ChatGlass;

        Topmost = chat.KeepOnTop;
        var pinText = chat.KeepOnTop ? "Stop keeping on top" : "Keep on top";
        PinButton.Content = chat.KeepOnTop ? PinnedGlyph : PinGlyph;
        PinButton.ToolTip = pinText;
        AutomationProperties.SetName(PinButton, pinText);
        CloseButton.ToolTip = HotkeyHint("Hide", settings.Hotkeys.ToggleChatGlassWindow);

        Backplate.Background = chat.GlassEnabled ? DimBrush(chat.BackgroundDimPercent) : FrameBrush;

        if (_web?.CoreWebView2 is { } core)
        {
            core.Profile.PreferredColorScheme = ToColorScheme(chat.Theme);
            var zoom = chat.ZoomPercent / 100.0;
            if (Math.Abs(_web.ZoomFactor - zoom) > 0.005)
            {
                _web.ZoomFactor = zoom;
            }
        }

        RequestPageState();
    }

    /// <summary>Replaces the user stylesheet (CGG-012) and re-applies the page state.</summary>
    public void SetUserCss(string? userCss)
    {
        _userCss = userCss;
        RequestPageState();
    }

    /// <summary>Reloads the page.</summary>
    public void Reload() => _web?.CoreWebView2?.Reload();

    /// <summary>Navigates back to ChatGPT's start page.</summary>
    public void GoHome() => _web?.CoreWebView2?.Navigate(ChatGlassNavigation.Home.AbsoluteUri);

    /// <summary>The ChatGPT address currently shown, for "Open in browser"; ChatGPT home when elsewhere.</summary>
    public Uri CurrentChatGptAddress =>
        Uri.TryCreate(_web?.CoreWebView2?.Source, UriKind.Absolute, out var source) && ChatGlassNavigation.IsChatGpt(source)
            ? source
            : ChatGlassNavigation.Home;

    /// <summary>Closes for real (app exit); a normal close request only hides the window.</summary>
    public void CloseForExit()
    {
        _allowClose = true;
        Close();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        // Added after WindowChrome's own hook, so it runs first and owns the resize bands (CGG-027).
        HwndSource.FromHwnd(Handle)?.AddHook(OnResizeHitTest);

        var hwnd = Handle;
        // WPF clears to an opaque color unless told otherwise; transparent black lets DWM see through (CGG-001).
        if (HwndSource.FromHwnd(hwnd)?.CompositionTarget is { } target)
        {
            target.BackgroundColor = Colors.Transparent;
        }

        if (!OwnWindowComposition.EnablePerPixelAlpha(hwnd))
        {
            _logger.LogWarning("DWM refused per-pixel alpha; the ChatGPT Glass window will not be see-through");
        }

        if (_settings.ChatGlass.Placement is null)
        {
            // First launch: center on the window's monitor, shrunk to fit small screens (WPF's CenterScreen does not
            // shrink, and it would also override a restored placement, hence Manual startup location in XAML).
            if (OwnWindowComposition.TryGetWorkArea(hwnd, out var workArea, out var scale))
            {
                OwnWindowComposition.TrySetBounds(hwnd, ChatGlassLayout.DefaultBounds(workArea, scale));
            }
        }
        else if (_settings.ChatGlass.Placement is { } placement)
        {
            var bounds = PixelRect.FromOriginAndSize(placement.Left, placement.Top, placement.Width, placement.Height);
            if (!OwnWindowComposition.TrySetHiddenPlacement(hwnd, bounds))
            {
                _logger.LogWarning("Could not restore the ChatGPT Glass window placement (error {Error})", Marshal.GetLastPInvokeError());
            }

            if (placement.Maximized)
            {
                WindowState = WindowState.Maximized;
            }
        }
    }

    /// <summary>
    /// CGG-027: answers WM_NCHITTEST for the invisible resize bands and the larger corner handles; everything else
    /// (caption drag, buttons, page) is left to WindowChrome.
    /// </summary>
    private nint OnResizeHitTest(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
    {
        const int WmNcHitTest = 0x0084;
        if (msg != WmNcHitTest || WindowState != WindowState.Normal || ResizeMode != ResizeMode.CanResize ||
            !OwnWindowComposition.TryGetBounds(hwnd, out var bounds))
        {
            return 0;
        }

        // lParam holds signed 16-bit screen coordinates (negative on monitors left of or above the primary).
        var x = unchecked((short)(lParam.ToInt64() & 0xFFFF)) - bounds.Left;
        var y = unchecked((short)((lParam.ToInt64() >> 16) & 0xFFFF)) - bounds.Top;
        var scale = VisualTreeHelper.GetDpi(this).DpiScaleX;
        var zone = ResizeZones.Classify(
            x, y, bounds.Width, bounds.Height,
            (int)Math.Round(ResizeZones.EdgeDip * scale),
            (int)Math.Round(ResizeZones.CornerDip * scale));

        var code = zone switch
        {
            ResizeZone.Left => 10, // HTLEFT
            ResizeZone.Right => 11, // HTRIGHT
            ResizeZone.Top => 12, // HTTOP
            ResizeZone.TopLeft => 13, // HTTOPLEFT
            ResizeZone.TopRight => 14, // HTTOPRIGHT
            ResizeZone.Bottom => 15, // HTBOTTOM
            ResizeZone.BottomLeft => 16, // HTBOTTOMLEFT
            ResizeZone.BottomRight => 17, // HTBOTTOMRIGHT
            _ => 0,
        };
        if (code == 0)
        {
            return 0;
        }

        handled = true;
        return code;
    }

    private static SolidColorBrush Freeze(SolidColorBrush brush)
    {
        brush.Freeze();
        return brush;
    }

    private static SolidColorBrush DimBrush(int percent) =>
        Freeze(new SolidColorBrush(Color.FromArgb((byte)Math.Round(percent * 255 / 100.0), 0, 0, 0)));

    private static string HotkeyHint(string text, Core.Hotkeys.KeyChord chord) => chord.IsNone ? text : $"{text} ({chord})";

    private static CoreWebView2PreferredColorScheme ToColorScheme(ChatGlassTheme theme) => theme switch
    {
        ChatGlassTheme.Dark => CoreWebView2PreferredColorScheme.Dark,
        ChatGlassTheme.Light => CoreWebView2PreferredColorScheme.Light,
        _ => CoreWebView2PreferredColorScheme.Auto,
    };

    private void RequestPageState()
    {
        var chat = _settings.ChatGlass;
        _desiredPageState = new GlassPageState(chat.GlassEnabled, GlassStyleSheet.Build(new GlassStyleOptions(chat.TextHalo, _userCss)));
        _ = SyncPageStateAsync();
    }

    /// <summary>
    /// Brings every document in line with <see cref="_desiredPageState"/>: future documents and frames through the
    /// document-created script, current ones through <c>ExecuteScriptAsync</c>. One sync runs at a time and loops
    /// until it has applied the latest state, so rapid toggles cannot interleave (CGG-002, CGG-003).
    /// </summary>
    private async Task SyncPageStateAsync()
    {
        if (_pageSyncRunning)
        {
            return;
        }

        _pageSyncRunning = true;
        try
        {
            while (_web?.CoreWebView2 is { } core && _desiredPageState is { } target && target != _appliedPageState)
            {
                // Add the new script before removing the old one, so no document is ever created without one.
                var previousId = _installScriptId;
                _installScriptId = await core.AddScriptToExecuteOnDocumentCreatedAsync(GlassPageScript.Install(target));
                if (previousId is not null)
                {
                    core.RemoveScriptToExecuteOnDocumentCreated(previousId);
                }

                var apply = GlassPageScript.Apply(target);
                await core.ExecuteScriptAsync(apply);
                foreach (var frame in _frames.ToArray())
                {
                    try
                    {
                        await frame.ExecuteScriptAsync(apply);
                    }
                    catch (Exception ex) when (ex is InvalidOperationException or COMException)
                    {
                        // The frame went away while we were applying; its Destroyed handler removes it.
                    }
                }

                _appliedPageState = target;
                _logger.LogDebug("Glass page state applied (enabled={Enabled}, {Length} chars of CSS)", target.Enabled, target.Css.Length);
            }
        }
        catch (Exception ex) when (ex is InvalidOperationException or COMException or ObjectDisposedException)
        {
            _logger.LogWarning(ex, "Could not apply the glass page state");
        }
        finally
        {
            _pageSyncRunning = false;
        }
    }

    private async Task CreateWebViewAsync()
    {
        if (_creatingWebView || _web is not null)
        {
            return;
        }

        _creatingWebView = true;
        HideStatus();
        try
        {
            _environment ??= await CoreWebView2Environment.CreateAsync(browserExecutableFolder: null, userDataFolder: _paths.WebViewDataDirectory);

            // CGG-001: transparent until the page paints, and wherever the page is transparent.
            var web = new WebView2 { DefaultBackgroundColor = System.Drawing.Color.Transparent };
            WebHost.Children.Add(web);
            _web = web;
            await web.EnsureCoreWebView2Async(_environment);

            var core = web.CoreWebView2;
            core.Settings.IsStatusBarEnabled = false; // its opaque link-preview bubble would sit on the glass
#if DEBUG
            core.Settings.AreDevToolsEnabled = true;
#else
            core.Settings.AreDevToolsEnabled = false;
#endif
            core.Profile.PreferredColorScheme = ToColorScheme(_settings.ChatGlass.Theme);
            // CGG-017: the site's own interface says the product word replacement instead of "ChatGPT".
            await core.AddScriptToExecuteOnDocumentCreatedAsync(ChatGlassBranding.InterfaceRenameScript());
            core.NavigationStarting += OnNavigationStarting;
            core.NewWindowRequested += OnNewWindowRequested;
            core.ProcessFailed += OnProcessFailed;
            core.FrameCreated += OnFrameCreated;
            web.ZoomFactor = _settings.ChatGlass.ZoomPercent / 100.0;
            web.ZoomFactorChanged += OnZoomFactorChanged;

            // The glass script must be registered before the first document is created.
            _appliedPageState = null;
            RequestPageState();
            await SyncPageStateAsync();

            core.Navigate(ChatGlassNavigation.Home.AbsoluteUri);
            _logger.LogInformation("ChatGPT view created (WebView2 runtime {Version})", _environment.BrowserVersionString);
        }
        catch (WebView2RuntimeNotFoundException ex)
        {
            _logger.LogError(ex, "The WebView2 runtime is not installed");
            DisposeWebView();
            ShowStatus(
                $"{ChatGlassBranding.ProductName} needs the Microsoft Edge WebView2 Runtime, which is not installed on this PC.",
                "Get WebView2",
                () => _controller.OpenInBrowser(WebViewRuntimeDownload));
        }
        catch (Exception ex) when (ex is COMException or InvalidOperationException or UnauthorizedAccessException or ArgumentException)
        {
            _logger.LogError(ex, "Could not create the ChatGPT view");
            DisposeWebView();
            _environment = null;
            ShowStatus($"ChatGPT could not be loaded: {ex.Message}", "Try again", () => _ = CreateWebViewAsync());
        }
        finally
        {
            _creatingWebView = false;
        }
    }

    private void DisposeWebView()
    {
        if (_web is null)
        {
            return;
        }

        _web.ZoomFactorChanged -= OnZoomFactorChanged;
        if (_web.CoreWebView2 is { } core)
        {
            core.NavigationStarting -= OnNavigationStarting;
            core.NewWindowRequested -= OnNewWindowRequested;
            core.ProcessFailed -= OnProcessFailed;
            core.FrameCreated -= OnFrameCreated;
        }

        WebHost.Children.Remove(_web);
        _web.Dispose();
        _web = null;
        _frames.Clear();
        _installScriptId = null;
        _appliedPageState = null;
    }

    /// <summary>CGG-011: ChatGPT and its sign-in flow stay here; links to other sites open in the default browser.</summary>
    private void OnNavigationStarting(object? sender, CoreWebView2NavigationStartingEventArgs e)
    {
        if (!Uri.TryCreate(e.Uri, UriKind.Absolute, out var target))
        {
            e.Cancel = true;
            return;
        }

        Uri.TryCreate(_web?.CoreWebView2?.Source, UriKind.Absolute, out var current);
        switch (ChatGlassNavigation.ForNavigation(target, current, e.IsUserInitiated, e.IsRedirected))
        {
            case NavigationTarget.DefaultBrowser:
                e.Cancel = true;
                _controller.OpenInBrowser(target);
                break;

            case NavigationTarget.Blocked:
                e.Cancel = true;
                _logger.LogInformation("Blocked a navigation to a {Scheme}: address", target.Scheme);
                break;
        }
    }

    private void OnNewWindowRequested(object? sender, CoreWebView2NewWindowRequestedEventArgs e)
    {
        if (!Uri.TryCreate(e.Uri, UriKind.Absolute, out var target))
        {
            e.Handled = true;
            return;
        }

        switch (ChatGlassNavigation.ForNewWindow(target))
        {
            case NavigationTarget.InApp:
                // A sign-in popup: WebView2 opens it in its own window, sharing this profile.
                break;

            case NavigationTarget.DefaultBrowser:
                e.Handled = true;
                _controller.OpenInBrowser(target);
                break;

            default:
                e.Handled = true;
                _logger.LogInformation("Blocked a new window for a {Scheme}: address", target.Scheme);
                break;
        }
    }

    /// <summary>CGG-014: recover from browser-process failures instead of leaving a dead view.</summary>
    private void OnProcessFailed(object? sender, CoreWebView2ProcessFailedEventArgs e)
    {
        _logger.LogWarning("WebView2 process failure: {Kind} ({Reason}, exit code {ExitCode})", e.ProcessFailedKind, e.Reason, e.ExitCode);
        switch (e.ProcessFailedKind)
        {
            case CoreWebView2ProcessFailedKind.BrowserProcessExited:
                // The control is unusable now; rebuild it (and its environment) once this event has returned.
                Dispatcher.BeginInvoke(async () =>
                {
                    DisposeWebView();
                    _environment = null;
                    await CreateWebViewAsync();
                });
                break;

            case CoreWebView2ProcessFailedKind.RenderProcessExited:
            case CoreWebView2ProcessFailedKind.RenderProcessUnresponsive:
                _web?.CoreWebView2?.Reload();
                break;
        }
    }

    private void OnFrameCreated(object? sender, CoreWebView2FrameCreatedEventArgs e)
    {
        var frame = e.Frame;
        _frames.Add(frame);
        frame.Destroyed += (_, _) => _frames.Remove(frame);
    }

    private void OnZoomFactorChanged(object? sender, EventArgs e)
    {
        if (_web is null)
        {
            return;
        }

        var percent = (int)Math.Round(_web.ZoomFactor * 100);
        if (percent != _settings.ChatGlass.ZoomPercent)
        {
            _controller.Update(chat => chat.ZoomPercent = percent);
        }
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        if (_allowClose)
        {
            return;
        }

        // The close button, Alt+F4 and the taskbar's "Close window" hide the window; Exit is in the menus.
        e.Cancel = true;
        _controller.HideWindow();
    }

    // A maximized frameless window extends past the monitor by its resize border; keep content on-screen.
    // (Maximize: double-click the caption strip, or Win+Up.)
    private void UpdateMaximizedLayout() =>
        Root.Margin = WindowState == WindowState.Maximized ? SystemParameters.WindowResizeBorderThickness : default;

    /// <summary>
    /// CGG-016: shows the caption buttons while the pointer is over the caption strip (and no other window covers it),
    /// or while the "More options" menu is open; hides them otherwise.
    /// </summary>
    private void UpdateCaptionVisibility()
    {
        var hwnd = Handle;
        if (hwnd == 0 || PresentationSource.FromVisual(TitleBar) is null)
        {
            return;
        }

        var dpi = VisualTreeHelper.GetDpi(TitleBar);
        var origin = TitleBar.PointToScreen(new Point(0, 0));
        var strip = PixelRect.FromOriginAndSize(
            (int)Math.Round(origin.X),
            (int)Math.Round(origin.Y),
            (int)Math.Round(TitleBar.ActualWidth * dpi.DpiScaleX),
            (int)Math.Round(TitleBar.ActualHeight * dpi.DpiScaleY));
        SetCaptionShown(_menuOpen || OwnWindowComposition.IsCursorOver(hwnd, strip));
    }

    private void SetCaptionShown(bool shown)
    {
        if (shown == _captionShown)
        {
            return;
        }

        _captionShown = shown;
        CaptionButtons.BeginAnimation(OpacityProperty, new DoubleAnimation(shown ? 1.0 : 0.0, shown ? CaptionFadeIn : CaptionFadeOut));
    }

    private void ShowStatus(string message, string? actionText, Action? action)
    {
        StatusText.Text = message;
        _statusAction = action;
        StatusAction.Content = actionText;
        StatusAction.Visibility = action is null ? Visibility.Collapsed : Visibility.Visible;
        StatusPanel.Visibility = Visibility.Visible;
    }

    private void HideStatus()
    {
        StatusPanel.Visibility = Visibility.Collapsed;
        _statusAction = null;
    }

    private void OnStatusActionClick(object sender, RoutedEventArgs e) => _statusAction?.Invoke();

    private void OnPinButtonClick(object sender, RoutedEventArgs e) => _controller.Update(chat => chat.KeepOnTop = !chat.KeepOnTop);

    private void OnMinimizeClick(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void OnCloseClick(object sender, RoutedEventArgs e) => _controller.HideWindow();

    private void OnMenuButtonClick(object sender, RoutedEventArgs e)
    {
        var menu = ChatGlassMenu.Build(_controller, _settings);
        menu.PlacementTarget = MenuButton;
        menu.Placement = PlacementMode.Bottom;
        menu.Closed += (_, _) => _menuOpen = false;
        _menuOpen = true;
        menu.IsOpen = true;
    }
}
