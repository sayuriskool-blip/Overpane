using System.Windows;
using Microsoft.Extensions.Logging;
using Overpane.Core.Diagnostics;
using Overpane.Core.Journal;
using Overpane.Core.Startup;
using Overpane.Platform.Windows;

namespace Overpane.App.Recovery;

/// <summary>
/// <c>Overpane.exe --restore-all</c>: developer safety net (AGENTS.md §8). Replays the window journal now, reports
/// the result in a message box, and exits (0 = everything restored, 1 = some changes could not be reverted).
/// </summary>
internal static class RestoreAllMode
{
    public static int Run(AppPaths paths)
    {
        using var logProvider = new RollingFileLoggerProvider(paths.LogDirectory, prefix: "restore-all");
        var logger = logProvider.CreateLogger("Overpane.RestoreAll");

        var journal = WindowJournal.Open(paths.JournalFile);
        var summary = new JournalReplayer(journal, logger).Replay();

        var message = summary == default
            ? "There was nothing to restore."
            : $"Restored {summary.Reverted} window change(s); {summary.Stale} belonged to windows that no longer exist." +
              (summary.Complete ? string.Empty : $"\n\n{summary.Failed} change(s) could not be reverted (the window is not responding or runs as administrator). See restore-all.log.");
        MessageBox.Show(message, "Overpane – restore all windows", MessageBoxButton.OK, summary.Complete ? MessageBoxImage.Information : MessageBoxImage.Warning);

        return summary.Complete ? 0 : 1;
    }
}
