using System.Windows;
using Overpane.App.Shell;
using Overpane.Core.Startup;

namespace Overpane.App;

/// <summary>WPF application object. Owns process-level lifetime; everything else lives in <see cref="AppHost"/>.</summary>
public partial class App : Application
{
    private SingleInstance? _singleInstance;
    private AppHost? _host;

    /// <summary>File locations, set by <see cref="Program"/> before <see cref="Application.Run()"/>.</summary>
    internal AppPaths Paths { get; init; } = AppPaths.Resolve(AppContext.BaseDirectory);

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _singleInstance = SingleInstance.TryAcquire();
        if (_singleInstance is null)
        {
            // SHELL-085: a second launch asks the running instance to show its window, then exits.
            SingleInstance.SignalRunningInstance();
            Shutdown();
            return;
        }

        _host = new AppHost(this, Paths);
        _host.Start();
        _singleInstance.ListenForSignals(() => Dispatcher.BeginInvoke(() => _host?.ChatGlass.ShowWindow()));
    }

    protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        // SHELL-084: logoff/shutdown performs the same restore as Exit.
        _host?.ExitRequested("session ending");
        base.OnSessionEnding(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _host?.Dispose();
        _singleInstance?.Dispose();
        base.OnExit(e);
    }
}
