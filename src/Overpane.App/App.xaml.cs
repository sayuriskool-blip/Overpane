using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using H.NotifyIcon;

namespace Overpane.App;

/// <summary>
/// Application entry. M0 skeleton: single instance + tray icon with Exit.
/// M1 adds logging, the exception handler, settings, the window tracker, the journal and the watchdog.
/// </summary>
public partial class App : Application
{
    private const string SingleInstanceMutexName = @"Local\Overpane.SingleInstance";

    private Mutex? _singleInstanceMutex;
    private bool _ownsSingleInstanceMutex;
    private TaskbarIcon? _trayIcon;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _singleInstanceMutex = new Mutex(initiallyOwned: true, SingleInstanceMutexName, out _ownsSingleInstanceMutex);
        if (!_ownsSingleInstanceMutex)
        {
            // SHELL-085 (M1): signal the running instance to open Settings instead of exiting silently.
            Shutdown();
            return;
        }

        _trayIcon = CreateTrayIcon();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        // SHELL-041 (M1): restore every target (topmost, PiP-hidden, glass) before releasing resources.
        _trayIcon?.Dispose();

        if (_ownsSingleInstanceMutex)
        {
            _singleInstanceMutex?.ReleaseMutex();
        }

        _singleInstanceMutex?.Dispose();
        base.OnExit(e);
    }

    private TaskbarIcon CreateTrayIcon()
    {
        var exitItem = new MenuItem { Header = "Exit" };
        exitItem.Click += (_, _) => Shutdown();

        var trayIcon = new TaskbarIcon
        {
            ToolTipText = "Overpane",
            IconSource = new BitmapImage(new Uri("pack://application:,,,/Assets/overpane.ico", UriKind.Absolute)),
            ContextMenu = new ContextMenu { Items = { exitItem } },
        };
        trayIcon.ForceCreate();
        return trayIcon;
    }
}
