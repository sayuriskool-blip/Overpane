using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using H.NotifyIcon;
using H.NotifyIcon.Core;
using Overpane.Core.ChatGlass;
using Overpane.Core.Hotkeys;
using Overpane.Core.Settings;

namespace Overpane.App.Shell;

/// <summary>
/// Tray icon and its menu (SHELL-040). The ChatGPT Glass build shows only its own commands: show the window, glass,
/// keep on top, Settings and Exit (CGG-004, CGG-005, CGG-009).
/// </summary>
internal sealed class TrayController(AppHost host) : IDisposable
{
    private TaskbarIcon? _icon;
    private MenuItem? _glassItem;
    private MenuItem? _keepOnTopItem;

    public void Show()
    {
        var showItem = new MenuItem { Header = $"Show {ChatGlassBranding.ProductName}", FontWeight = FontWeights.SemiBold };
        showItem.Click += (_, _) => host.ChatGlass.ShowWindow();

        _glassItem = new MenuItem { Header = "Glass" };
        _glassItem.Click += (_, _) => host.ChatGlass.ToggleGlass();

        _keepOnTopItem = new MenuItem { Header = "Keep on top" };
        _keepOnTopItem.Click += (_, _) => host.ChatGlass.Update(chat => chat.KeepOnTop = !chat.KeepOnTop);

        var settingsItem = new MenuItem { Header = "Settings" };
        settingsItem.Click += (_, _) => host.ShowSettings();

        var exitItem = new MenuItem { Header = "Exit" };
        exitItem.Click += (_, _) => host.Exit();

        var menu = new ContextMenu();
        menu.Items.Add(showItem);
        menu.Items.Add(_glassItem);
        menu.Items.Add(_keepOnTopItem);
        menu.Items.Add(new Separator());
        menu.Items.Add(settingsItem);
        menu.Items.Add(exitItem);
        menu.Opened += (_, _) => Refresh(host.Settings.Current);

        _icon = new TaskbarIcon
        {
            ToolTipText = ChatGlassBranding.ProductName,
            IconSource = new BitmapImage(new Uri("pack://application:,,,/Assets/rrstudio.ico", UriKind.Absolute)),
            ContextMenu = menu,
            NoLeftClickDelay = true,
        };
        _icon.TrayLeftMouseUp += (_, _) => host.ChatGlass.ShowWindow();
        _icon.ForceCreate();
        Refresh(host.Settings.Current);
    }

    /// <summary>Non-modal balloon/toast from the tray icon.</summary>
    public void ShowNotification(string title, string message) =>
        _icon?.ShowNotification(title, message, NotificationIcon.Info);

    public void Dispose()
    {
        _icon?.Dispose();
        _icon = null;
    }

    private void Refresh(OverpaneSettings settings)
    {
        if (_glassItem is null || _keepOnTopItem is null)
        {
            return;
        }

        _glassItem.IsChecked = settings.ChatGlass.GlassEnabled;
        _glassItem.InputGestureText = Gesture(settings.Hotkeys.ToggleGlass);
        _keepOnTopItem.IsChecked = settings.ChatGlass.KeepOnTop;
    }

    private static string Gesture(KeyChord chord) => chord.IsNone ? string.Empty : chord.ToString();
}
