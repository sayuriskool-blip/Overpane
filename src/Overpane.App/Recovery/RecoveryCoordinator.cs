using System.Diagnostics;
using System.IO;
using Microsoft.Extensions.Logging;
using Overpane.Core.Journal;
using Overpane.Core.Startup;
using Overpane.Platform.Windows;

namespace Overpane.App.Recovery;

/// <summary>
/// Owns crash safety for the normal app (SHELL-080…082, ADR-0005): the window journal, the
/// <see cref="IWindowMutator"/> every feature must use, startup replay, the watchdog process, and the
/// clean-shutdown marker. Startup order: <see cref="ReplayOnStartup"/> → <see cref="MarkRunning"/> →
/// <see cref="StartWatchdog"/>. Exit: <see cref="RestoreAll"/> → <see cref="MarkCleanShutdown"/>.
/// </summary>
internal sealed class RecoveryCoordinator : IDisposable
{
    private const int MaxWatchdogRestarts = 3;

    private readonly AppPaths _paths;
    private readonly ILogger _logger;
    private readonly Lock _gate = new();
    private Process? _watchdog;
    private int _watchdogRestarts;
    private bool _lastRestoreComplete;
    private bool _disposed;

    public RecoveryCoordinator(AppPaths paths, ILoggerFactory loggerFactory)
    {
        _paths = paths;
        _logger = loggerFactory.CreateLogger<RecoveryCoordinator>();

        var journal = WindowJournal.Open(paths.JournalFile);
        if (journal.LoadStatus == JournalLoadStatus.RecoveredFromCorruptFile)
        {
            _logger.LogError("Window journal was unreadable; backed up to {BackupPath}. Windows changed before the crash may need manual restoring", journal.BackupPath);
        }
        else if (journal.SkippedEntries > 0)
        {
            _logger.LogWarning("Skipped {Count} damaged journal entries", journal.SkippedEntries);
        }

        Mutator = new WindowMutator(journal, loggerFactory.CreateLogger<WindowMutator>());
    }

    /// <summary>The journaled mutator; features must change foreign windows only through it (AGENTS.md §5).</summary>
    public IWindowMutator Mutator { get; }

    /// <summary>
    /// Restores windows left changed by a previous run that did not exit cleanly (power loss, killed watchdog).
    /// Returns what was restored so the shell can tell the user (SHELL-082).
    /// </summary>
    public RevertSummary ReplayOnStartup()
    {
        if (Mutator.Journal.Count == 0)
        {
            return default;
        }

        _logger.LogWarning("Found {Count} unreverted window changes from a previous run", Mutator.Journal.Count);
        return new JournalReplayer(Mutator.Journal, _logger).Replay();
    }

    /// <summary>Removes the clean-shutdown marker so a crash of this run is detected by the watchdog.</summary>
    public void MarkRunning()
    {
        try
        {
            File.Delete(_paths.CleanShutdownMarkerFile);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(ex, "Could not remove the clean-shutdown marker; crash recovery may not trigger");
        }
    }

    /// <summary>Starts <c>Overpane.exe --watchdog &lt;pid&gt;</c> (SHELL-081); restarts it a few times if it dies.</summary>
    public void StartWatchdog()
    {
        var executable = Environment.ProcessPath;
        if (executable is null)
        {
            _logger.LogError("Cannot start the watchdog: process path unknown");
            return;
        }

        var startInfo = new ProcessStartInfo(executable)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var argument in LaunchOptions.WatchdogArguments(Environment.ProcessId))
        {
            startInfo.ArgumentList.Add(argument);
        }

        try
        {
            var watchdog = Process.Start(startInfo) ?? throw new InvalidOperationException("Process.Start returned null.");
            watchdog.EnableRaisingEvents = true;
            watchdog.Exited += OnWatchdogExited;
            lock (_gate)
            {
                _watchdog?.Dispose();
                _watchdog = watchdog;
            }

            _logger.LogInformation("Watchdog started (pid {Pid})", watchdog.Id);
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            _logger.LogError(ex, "Could not start the watchdog; crash recovery falls back to the next startup");
        }
    }

    /// <summary>Reverts every journaled change (SHELL-041). Returns true when nothing was left unrestored.</summary>
    public bool RestoreAll()
    {
        var summary = Mutator.RevertAll();
        _lastRestoreComplete = summary.Complete;
        if (!summary.Complete)
        {
            _logger.LogWarning("{Count} window changes could not be reverted; the watchdog will retry after exit", summary.Failed);
        }

        return _lastRestoreComplete;
    }

    /// <summary>
    /// Writes the clean-shutdown marker, but only if the last <see cref="RestoreAll"/> left nothing behind;
    /// otherwise the watchdog replays the remaining entries after this process exits.
    /// </summary>
    public void MarkCleanShutdown()
    {
        if (!_lastRestoreComplete || Mutator.Journal.Count != 0)
        {
            return;
        }

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_paths.CleanShutdownMarkerFile)!);
            File.WriteAllText(_paths.CleanShutdownMarkerFile, DateTime.UtcNow.ToString("O"));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(ex, "Could not write the clean-shutdown marker; the watchdog will replay an empty journal");
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            _disposed = true;
            if (_watchdog is not null)
            {
                // Never kill the watchdog: it must outlive us to observe our exit.
                _watchdog.Exited -= OnWatchdogExited;
                _watchdog.Dispose();
                _watchdog = null;
            }
        }
    }

    private void OnWatchdogExited(object? sender, EventArgs e)
    {
        lock (_gate)
        {
            if (_disposed || !ReferenceEquals(sender, _watchdog))
            {
                return;
            }

            if (_watchdogRestarts >= MaxWatchdogRestarts)
            {
                _logger.LogError("Watchdog exited again; giving up after {Count} restarts", _watchdogRestarts);
                return;
            }

            _watchdogRestarts++;
        }

        _logger.LogWarning("Watchdog exited unexpectedly; restarting");
        StartWatchdog();
    }
}
