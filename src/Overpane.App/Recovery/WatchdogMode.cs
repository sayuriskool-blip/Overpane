using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Overpane.Core.Diagnostics;
using Overpane.Core.Startup;
using Overpane.Platform.Recovery;

namespace Overpane.App.Recovery;

/// <summary>
/// <c>Overpane.exe --watchdog &lt;pid&gt;</c> (SHELL-081): no UI; waits for the main process and replays the window
/// journal if it exits without a clean shutdown. Logs to <c>watchdog.log</c>.
/// </summary>
internal static class WatchdogMode
{
    public static int Run(LaunchOptions options, AppPaths paths)
    {
        using var logProvider = new RollingFileLoggerProvider(paths.LogDirectory, prefix: "watchdog");
        var logger = logProvider.CreateLogger("Overpane.Watchdog");

        try
        {
            using var self = Process.GetCurrentProcess();
            var result = Watchdog.WaitAndRecover(options.ParentProcessId!.Value, paths, logger, expectedParentName: self.ProcessName);
            return result.Outcome == WatchdogOutcome.Recovered && !result.Replay.Complete ? 1 : 0;
        }
#pragma warning disable CA1031 // The watchdog must never crash silently; log and exit with an error code.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            logger.LogCritical(ex, "Watchdog failed");
            return 1;
        }
    }
}
