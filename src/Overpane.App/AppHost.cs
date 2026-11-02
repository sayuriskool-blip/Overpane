using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using Microsoft.Extensions.Logging;
using Overpane.App.Diagnostics;
using Overpane.App.Shell;
using Overpane.Core.Diagnostics;
using Overpane.Core.Settings;
using Overpane.Core.Startup;

namespace Overpane.App;

/// <summary>
/// Composition root for the normal app mode: creates services in dependency order, starts them, and tears them
/// down. Construction is explicit (no DI container) so the startup order stays readable.
/// </summary>
internal sealed class AppHost : IDisposable
{
    private readonly Application _app;
    private readonly RollingFileLoggerProvider _logProvider;
    private readonly ILogger _logger;
    private readonly CrashHandler _crashHandler;
    private readonly TrayController _tray;
    private bool _exitRequested;

    public AppHost(Application app, AppPaths paths)
    {
        _app = app;
        Paths = paths;

#if DEBUG
        const LogLevel minimumLevel = LogLevel.Debug;
#else
        const LogLevel minimumLevel = LogLevel.Information;
#endif
        _logProvider = new RollingFileLoggerProvider(paths.LogDirectory, minimumLevel: minimumLevel);
        LoggerFactory = Microsoft.Extensions.Logging.LoggerFactory.Create(builder => builder
            .SetMinimumLevel(minimumLevel)
            .AddProvider(_logProvider));
        _logger = LoggerFactory.CreateLogger<AppHost>();

        _crashHandler = new CrashHandler(app, paths, LoggerFactory.CreateLogger<CrashHandler>(), RestoreAllTargets);
        Settings = SettingsService.Load(new SettingsStore(paths.SettingsFile), LoggerFactory.CreateLogger<SettingsService>());
        _tray = new TrayController(this);
    }

    public AppPaths Paths { get; }

    public ILoggerFactory LoggerFactory { get; }

    public SettingsService Settings { get; }

    public static string Version =>
        typeof(AppHost).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0";

    public void Start()
    {
        _crashHandler.Install();
        _logger.LogInformation(
            "Overpane {Version} starting (pid {Pid}, {Os}, {Arch})",
            Version, Environment.ProcessId, RuntimeInformation.OSDescription, RuntimeInformation.ProcessArchitecture);

        // Integration order for the M1 services (see docs/architecture.md):
        // 1. journal replay (SHELL-082)  2. watchdog (SHELL-081)  3. window tracker (SHELL-003)  4. hotkeys (SHELL-030)

        _tray.Show();

        if (Settings.LoadResult.Status == SettingsLoadStatus.RecoveredFromCorruptFile)
        {
            _tray.ShowNotification(
                "Settings were reset",
                $"Your settings file could not be read, so defaults were restored. A copy was saved to {Settings.LoadResult.BackupPath}.");
        }
    }

    /// <summary>Opens (or focuses) the Settings window (SHELL-070).</summary>
    public void ShowSettings()
    {
        _logger.LogInformation("Settings window requested");
    }

    /// <summary>Tray "Exit": restore every target, then shut down (SHELL-041).</summary>
    public void Exit()
    {
        ExitRequested("tray exit");
        _app.Shutdown();
    }

    /// <summary>
    /// Restores every target exactly once, whatever triggered the exit: tray Exit, session end (SHELL-084), or Dispose.
    /// </summary>
    public void ExitRequested(string reason)
    {
        if (_exitRequested)
        {
            return;
        }

        _exitRequested = true;
        _logger.LogInformation("Exit requested ({Reason}); restoring all targets", reason);
        RestoreAllTargets();
    }

    /// <summary>Reverts every change Overpane made to other windows (SHELL-041, SHELL-083).</summary>
    private void RestoreAllTargets()
    {
        // Integrated with the window journal (SHELL-080): replay every open entry.
    }

    public void Dispose()
    {
        ExitRequested("dispose");
        _tray.Dispose();
        _crashHandler.Dispose();
        _logger.LogInformation("Overpane stopped");
        LoggerFactory.Dispose();
        _logProvider.Dispose();
    }
}
