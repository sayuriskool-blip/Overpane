using Microsoft.Extensions.Logging;
using Overpane.Core.Journal;

namespace Overpane.Platform.Windows;

/// <summary>
/// Replays a journal left behind by a process that did not exit cleanly (SHELL-081, SHELL-082) or on demand
/// (<c>--restore-all</c>). Every entry whose window still belongs to the same process instance is restored and removed;
/// entries for vanished windows are dropped; entries that cannot be restored now are kept. Idempotent.
/// </summary>
public sealed class JournalReplayer(WindowJournal journal, ILogger logger)
{
    /// <summary>Restores everything in the journal, newest first.</summary>
    public RevertSummary Replay()
    {
        var entries = journal.Snapshot();
        if (entries.Count == 0)
        {
            return default;
        }

        logger.LogInformation("Replaying {Count} journal entries from {Path}", entries.Count, journal.FilePath);
        var summary = JournalReverter.RevertAll(journal, entries, logger);
        logger.LogInformation(
            "Journal replay finished: {Reverted} restored, {Stale} already gone, {Failed} kept for retry",
            summary.Reverted, summary.Stale, summary.Failed);
        return summary;
    }
}
