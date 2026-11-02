using System.Globalization;

namespace Overpane.Core.Startup;

/// <summary>How the executable was asked to run. One exe hosts every process role (architecture.md, process model).</summary>
public enum LaunchMode
{
    /// <summary>The normal tray application.</summary>
    Normal,

    /// <summary>Crash-recovery watchdog for a main process (SHELL-081, ADR-0005).</summary>
    Watchdog,

    /// <summary>Replay the window-state journal now, then exit (developer safety net, AGENTS.md §8).</summary>
    RestoreAll,

    /// <summary>Elevated helper for admin targets (SHELL-061, ADR-0006). Implemented in M5.</summary>
    ElevatedHelper,
}

/// <summary>Parsed command line.</summary>
/// <param name="Mode">Process role.</param>
/// <param name="ParentProcessId">For <see cref="LaunchMode.Watchdog"/>: the main process to watch.</param>
/// <param name="PipeName">For <see cref="LaunchMode.ElevatedHelper"/>: pipe to connect to.</param>
/// <param name="PipeToken">For <see cref="LaunchMode.ElevatedHelper"/>: authentication token.</param>
public sealed record LaunchOptions(
    LaunchMode Mode,
    int? ParentProcessId = null,
    string? PipeName = null,
    string? PipeToken = null)
{
    public const string WatchdogSwitch = "--watchdog";
    public const string RestoreAllSwitch = "--restore-all";
    public const string ElevatedHelperSwitch = "--elevated-helper";

    /// <summary>The normal tray application.</summary>
    public static LaunchOptions Normal { get; } = new(LaunchMode.Normal);

    /// <summary>Command-line arguments that launch a watchdog for <paramref name="parentProcessId"/>.</summary>
    public static string[] WatchdogArguments(int parentProcessId) =>
        [WatchdogSwitch, parentProcessId.ToString(CultureInfo.InvariantCulture)];

    /// <summary>Parses the process arguments (excluding the executable path).</summary>
    public static bool TryParse(IReadOnlyList<string> args, out LaunchOptions options, out string? error)
    {
        ArgumentNullException.ThrowIfNull(args);
        options = Normal;
        error = null;

        if (args.Count == 0)
        {
            return true;
        }

        switch (args[0])
        {
            case WatchdogSwitch when args.Count == 2 &&
                int.TryParse(args[1], NumberStyles.None, CultureInfo.InvariantCulture, out var pid) && pid > 0:
                options = new LaunchOptions(LaunchMode.Watchdog, ParentProcessId: pid);
                return true;

            case WatchdogSwitch:
                error = $"Usage: {WatchdogSwitch} <parent-process-id>";
                return false;

            case RestoreAllSwitch when args.Count == 1:
                options = new LaunchOptions(LaunchMode.RestoreAll);
                return true;

            case ElevatedHelperSwitch when args.Count == 3 && args[1].Length > 0 && args[2].Length > 0:
                options = new LaunchOptions(LaunchMode.ElevatedHelper, PipeName: args[1], PipeToken: args[2]);
                return true;

            case ElevatedHelperSwitch:
                error = $"Usage: {ElevatedHelperSwitch} <pipe-name> <token>";
                return false;

            default:
                error = $"Unknown arguments: {string.Join(' ', args)}";
                return false;
        }
    }
}
