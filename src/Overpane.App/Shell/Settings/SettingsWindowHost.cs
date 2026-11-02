using System.Windows;
using Overpane.App.Shell.Hotkeys;
using Overpane.Core.Settings;
using Overpane.Core.Startup;

namespace Overpane.App.Shell.Settings;

/// <summary>Keeps at most one <see cref="SettingsWindow"/> open and brings it forward on repeat requests (SHELL-070).</summary>
internal sealed class SettingsWindowHost(SettingsService settings, HotkeyService hotkeys, AppPaths paths)
{
    private SettingsWindow? _window;

    /// <summary>Opens the Settings window, or restores and focuses it if already open.</summary>
    public void Show()
    {
        if (_window is null)
        {
            _window = new SettingsWindow(settings, hotkeys, paths);
            _window.Closed += (_, _) => _window = null;
            _window.Show();
        }
        else if (_window.WindowState == WindowState.Minimized)
        {
            _window.WindowState = WindowState.Normal;
        }

        _window.Activate();
    }

    /// <summary>Closes the window if open (used on exit).</summary>
    public void Close() => _window?.Close();
}
