using System.Windows.Controls;
using System.Windows.Media.Imaging;
using H.NotifyIcon;
using H.NotifyIcon.Core;

namespace Overpane.App.Shell;

/// <summary>Tray icon and its menu (SHELL-040).</summary>
internal sealed class TrayController(AppHost host) : IDisposable
{
    private TaskbarIcon? _icon;

    /// <summary>"Minimize all PiPs" (PIP-074); enabled once PiP exists (M3).</summary>
    public MenuItem MinimizeAllPipsItem { get; } = new() { Header = "Minimize all PiPs", IsEnabled = false };

    /// <summary>"Minimize &amp; close all PiPs" (PIP-075); enabled once PiP exists (M3).</summary>
    public MenuItem MinimizeAndCloseAllPipsItem { get; } = new() { Header = "Minimize & close all PiPs", IsEnabled = false };

    /// <summary>"Disable Always on Top for all windows" (AOT-004); enabled in M2.</summary>
    public MenuItem DisableAllAlwaysOnTopItem { get; } = new() { Header = "Disable Always on Top for all windows", IsEnabled = false };

    /// <summary>"Pause toolbar" (SHELL-026); enabled in M2.</summary>
    public MenuItem PauseToolbarItem { get; } = new() { Header = "Pause toolbar", IsCheckable = true, IsEnabled = false };

    public void Show()
    {
        var settingsItem = new MenuItem { Header = "Settings" };
        settingsItem.Click += (_, _) => host.ShowSettings();

        var exitItem = new MenuItem { Header = "Exit" };
        exitItem.Click += (_, _) => host.Exit();

        var menu = new ContextMenu();
        menu.Items.Add(settingsItem);
        menu.Items.Add(new Separator());
        menu.Items.Add(MinimizeAllPipsItem);
        menu.Items.Add(MinimizeAndCloseAllPipsItem);
        menu.Items.Add(DisableAllAlwaysOnTopItem);
        menu.Items.Add(new Separator());
        menu.Items.Add(PauseToolbarItem);
        menu.Items.Add(new Separator());
        menu.Items.Add(exitItem);

        _icon = new TaskbarIcon
        {
            ToolTipText = "Overpane",
            IconSource = new BitmapImage(new Uri("pack://application:,,,/Assets/overpane.ico", UriKind.Absolute)),
            ContextMenu = menu,
            NoLeftClickDelay = true,
        };
        _icon.TrayLeftMouseUp += (_, _) => host.ShowSettings();
        _icon.ForceCreate();
    }

    /// <summary>Non-modal balloon/toast from the tray icon.</summary>
    public void ShowNotification(string title, string message) =>
        _icon?.ShowNotification(title, message, NotificationIcon.Info);

    public void Dispose()
    {
        _icon?.Dispose();
        _icon = null;
    }
}
