using System.ComponentModel;
using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Overpane.Core.Journal;
using Overpane.Core.Startup;
using Overpane.Platform.Windows;

namespace Overpane.Platform.Recovery;

/// <summary>What the watchdog did after its parent exited.</summary>
public enum WatchdogOutcome
{
    /// <summary>The parent wrote the clean-shutdown marker; nothing to recover.</summary>
    CleanShutdown,

    /// <summary>The parent died without a clean shutdown; the journal was replayed.</summary>
    Recovered,

    /// <summary>Waiting was cancelled before the parent exited.</summary>
    Cancelled,
}

/// <summary>Result of <see cref="Watchdog.WaitAndRecover"/>.</summary>
/// <param name="Outcome">What happened.</param>
/// <param name="Replay">Replay totals when <paramref name="Outcome"/> is <see cref="WatchdogOutcome.Recovered"/>.</param>
public readonly record struct WatchdogResult(WatchdogOutcome Outcome, RevertSummary Replay);

/// <summary>
/// Crash-recovery watchdog logic (SHELL-081, ADR-0005): wait for the main process to exit; if it did not leave the
/// clean-shutdown marker, replay the window journal so no window stays hidden, transparent or topmost.
/// </summary>
public static class Watchdog
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(250);

    /// <param name="parentProcessId">The main process to watch.</param>
    /// <param name="paths">Locations of the journal and the clean-shutdown marker.</param>
    /// <param name="logger">Logger.</param>
    /// <param name="expectedParentName">
    /// When set, a process with that id but a different name is treated as a recycled id (the parent is already gone).
    /// </param>
    /// <param name="cancellationToken">Stops waiting (tests, shutdown).</param>
    public static WatchdogResult WaitAndRecover(
        int parentProcessId,
        AppPaths paths,
        ILogger logger,
        string? expectedParentName = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(logger);

        using (var parent = TryOpenParent(parentProcessId, expectedParentName, logger))
        {
            if (parent is not null)
            {
                logger.LogInformation("Watching process {Pid}", parentProcessId);
                while (!parent.WaitForExit(PollInterval))
                {
                    if (cancellationToken.IsCancellationRequested)
                    {
                        return new WatchdogResult(WatchdogOutcome.Cancelled, default);
                    }
                }
            }
        }

        if (File.Exists(paths.CleanShutdownMarkerFile))
        {
            logger.LogInformation("Process {Pid} exited cleanly", parentProcessId);
            return new WatchdogResult(WatchdogOutcome.CleanShutdown, default);
        }

        logger.LogWarning("Process {Pid} exited without a clean shutdown; restoring windows from the journal", parentProcessId);
        var journal = WindowJournal.Open(paths.JournalFile);
        var summary = new JournalReplayer(journal, logger).Replay();
        return new WatchdogResult(WatchdogOutcome.Recovered, summary);
    }

    private static Process? TryOpenParent(int processId, string? expectedName, ILogger logger)
    {
        Process process;
        try
        {
            process = Process.GetProcessById(processId);
        }
        catch (ArgumentException)
        {
            logger.LogInformation("Process {Pid} had already exited", processId);
            return null;
        }

        try
        {
            if (expectedName is not null && !string.Equals(process.ProcessName, expectedName, StringComparison.OrdinalIgnoreCase))
            {
                logger.LogInformation("Process id {Pid} now belongs to {Name}; the watched process had already exited", processId, process.ProcessName);
                process.Dispose();
                return null;
            }

            return process;
        }
        catch (Exception ex) when (ex is InvalidOperationException or Win32Exception)
        {
            // Exited between lookup and inspection.
            process.Dispose();
            return null;
        }
    }
}
