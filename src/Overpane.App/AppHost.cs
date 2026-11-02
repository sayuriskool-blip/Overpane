using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using Microsoft.Extensions.Logging;
using Overpane.App.Diagnostics;
using Overpane.App.Features.ChatGlass;
using Overpane.App.Recovery;
using Overpane.App.Shell;
using Overpane.App.Shell.Hotkeys;
using Overpane.App.Shell.Settings;
using Overpane.Core.Diagnostics;
using Overpane.Core.Settings;
using Overpane.Core.Startup;
using Overpane.Core.Windows;
using Overpane.Platform.Windows;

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
    private readonly RecoveryCoordinator _recovery;
    private readonly WindowTracker _tracker;
    private readonly HotkeyService _hotkeys;
    private readonly SettingsWindowHost _settingsWindow;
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
        _recovery = new RecoveryCoordinator(paths, LoggerFactory);
        _tracker = new WindowTracker(LoggerFactory.CreateLogger<WindowTracker>());
        _hotkeys = new HotkeyService(Settings, LoggerFactory.CreateLogger<HotkeyService>());
        _settingsWindow = new SettingsWindowHost(Settings, _hotkeys, paths);
        _tray = new TrayController(this);
        ChatGlass = new ChatGlassController(this);
    }

    public AppPaths Paths { get; }

    public ILoggerFactory LoggerFactory { get; }

    public SettingsService Settings { get; }

    /// <summary>The only way features may change other applications' windows (ADR-0005, AGENTS.md §5).</summary>
    public IWindowMutator WindowMutator => _recovery.Mutator;

    /// <summary>System-wide window events, raised on the UI thread (SHELL-003).</summary>
    public WindowTracker Tracker => _tracker;

    /// <summary>Global hotkeys from settings; features subscribe to <see cref="HotkeyService.HotkeyPressed"/> (SHELL-030).</summary>
    public HotkeyService Hotkeys => _hotkeys;

    /// <summary>The ChatGPT Glass window (special build, docs/special/chatgpt-glass.md).</summary>
    public ChatGlassController ChatGlass { get; }

    public static string Version =>
        typeof(AppHost).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0";

    public void Start()
    {
        _crashHandler.Install();
        _logger.LogInformation(
            "Overpane {Version} starting (pid {Pid}, {Os}, {Arch})",
            Version, Environment.ProcessId, RuntimeInformation.OSDescription, RuntimeInformation.ProcessArchitecture);

        // Crash safety comes first: undo anything a previous run left behind, then arm the watchdog
        // before any feature can change a window (SHELL-082, SHELL-081).
        var replay = _recovery.ReplayOnStartup();
        _recovery.MarkRunning();
        _recovery.StartWatchdog();

        // The tracker delivers WinEvents through this (UI) thread's message loop (SHELL-003).
        _tracker.WindowEvent += OnWindowEvent;
        _tracker.Start();

        // Features route their own actions from M2 on; until then presses are only logged by the service.
        _hotkeys.Start();

        _tray.Show();
        ChatGlass.Start();

        if (replay.Reverted > 0)
        {
            _tray.ShowNotification(
                "Windows restored",
                $"RRStudio restored {replay.Reverted} window change(s) left over from an unexpected exit.");
        }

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
        _settingsWindow.Show();
    }

    /// <summary>Non-modal notification from the tray icon.</summary>
    public void ShowNotification(string title, string message) => _tray.ShowNotification(title, message);

    /// <summary>Evaluates SHELL-001/002/050 eligibility with the live settings.</summary>
    public bool IsEligible(nint hwnd) =>
        WindowInspector.TryInspect(hwnd, out var snapshot) &&
        EligibilityRules.Evaluate(snapshot, Settings.Current.General).IsEligible;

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
        ChatGlass.SavePlacement();
        RestoreAllTargets();
    }

    /// <summary>
    /// Reverts every change Overpane made to other windows (SHELL-041, SHELL-083). The clean-shutdown marker is
    /// written only when nothing was left behind, so the watchdog retries anything that failed (ADR-0005).
    /// </summary>
    private void RestoreAllTargets()
    {
        if (_recovery.RestoreAll())
        {
            _recovery.MarkCleanShutdown();
        }
    }

    private void OnWindowEvent(object? sender, WindowEventArgs e)
    {
        if (e.Kind == TrackerEventKind.Foreground && _logger.IsEnabled(LogLevel.Debug) &&
            WindowInspector.TryInspect(e.Handle, out var snapshot))
        {
            var eligibility = EligibilityRules.Evaluate(snapshot, Settings.Current.General);
            _logger.LogDebug(
                "Foreground 0x{Hwnd:X} {Process} [{Class}] eligible={Eligible} ({Reason})",
                e.Handle, snapshot.ProcessName, snapshot.ClassName, eligibility.IsEligible, eligibility.Reason);
        }
    }

    public void Dispose()
    {
        ExitRequested("dispose");
        ChatGlass.Dispose();
        _settingsWindow.Close();
        _hotkeys.Dispose();
        _tracker.WindowEvent -= OnWindowEvent;
        _tracker.Dispose();
        _tray.Dispose();
        _recovery.Dispose();
        _crashHandler.Dispose();
        _logger.LogInformation("Overpane stopped");
        LoggerFactory.Dispose();
        _logProvider.Dispose();
    }
}
