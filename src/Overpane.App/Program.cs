using System.IO;
using Overpane.Core.Startup;

namespace Overpane.App;

/// <summary>Process entry: dispatches the launch mode (normal app, watchdog, restore-all, elevated helper).</summary>
internal static class Program
{
    /// <summary>Exit code for unknown or malformed arguments.</summary>
    public const int ExitBadArguments = 2;

    /// <summary>Exit code for a mode this build does not implement yet.</summary>
    public const int ExitNotImplemented = 3;

    [STAThread]
    private static int Main(string[] args)
    {
        var paths = AppPaths.Resolve(AppContext.BaseDirectory);

        if (!LaunchOptions.TryParse(args, out var options, out var error))
        {
            BootstrapLog.Write(paths, $"Rejected command line: {error}");
            return ExitBadArguments;
        }

        switch (options.Mode)
        {
            case LaunchMode.Watchdog:
            case LaunchMode.RestoreAll:
                // M1 (SHELL-081, AGENTS.md §8): implemented with the window journal.
                BootstrapLog.Write(paths, $"Launch mode {options.Mode} is not implemented in this build.");
                return ExitNotImplemented;

            case LaunchMode.ElevatedHelper:
                // M5 (SHELL-061, ADR-0006).
                BootstrapLog.Write(paths, $"Launch mode {options.Mode} is not implemented in this build.");
                return ExitNotImplemented;

            default:
                var app = new App { Paths = paths };
                app.InitializeComponent();
                return app.Run();
        }
    }
}

/// <summary>Last-resort logging before the normal logging pipeline exists.</summary>
internal static class BootstrapLog
{
    public static void Write(AppPaths paths, string message)
    {
        try
        {
            Directory.CreateDirectory(paths.LogDirectory);
            File.AppendAllText(
                Path.Combine(paths.LogDirectory, "bootstrap.log"),
                $"{DateTime.UtcNow:O} {message}{Environment.NewLine}");
        }
        catch (IOException)
        {
            // Nothing else we can do this early.
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
