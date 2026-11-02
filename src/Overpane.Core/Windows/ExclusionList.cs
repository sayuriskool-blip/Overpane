namespace Overpane.Core.Windows;

/// <summary>
/// Matching for the user's program list (SHELL-050). Each entry is a program, optionally followed by
/// <c>|WindowClass</c> to narrow it to one window class:
/// <list type="bullet">
/// <item><c>notepad</c> or <c>notepad.exe</c>: the executable name, case-insensitive.</item>
/// <item><c>C:\Tools\app.exe</c>: a full path, case-insensitive (any entry containing a directory separator).</item>
/// <item><c>chrome|Chrome_WidgetWin_1</c>: program and exact window class (class match is case-sensitive, as in Win32).</item>
/// </list>
/// Blank entries are ignored. Every entry names a program, so a window whose process image cannot be queried
/// (for example a protected process) never matches.
/// </summary>
public static class ExclusionList
{
    private const char ClassSeparator = '|';

    /// <summary>True when any entry in <paramref name="entries"/> matches <paramref name="window"/>.</summary>
    public static bool Matches(IEnumerable<string>? entries, WindowSnapshot window)
    {
        ArgumentNullException.ThrowIfNull(window);
        if (entries is null)
        {
            return false;
        }

        foreach (var entry in entries)
        {
            if (EntryMatches(entry, window))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>True when a single list entry matches <paramref name="window"/>.</summary>
    public static bool EntryMatches(string? entry, WindowSnapshot window)
    {
        ArgumentNullException.ThrowIfNull(window);
        if (string.IsNullOrWhiteSpace(entry) || string.IsNullOrEmpty(window.ProcessImagePath))
        {
            return false;
        }

        var separator = entry.IndexOf(ClassSeparator, StringComparison.Ordinal);
        var program = (separator >= 0 ? entry[..separator] : entry).Trim();
        var windowClass = separator >= 0 ? entry[(separator + 1)..].Trim() : null;

        if (program.Length == 0)
        {
            return false;
        }

        if (!string.IsNullOrEmpty(windowClass) && !string.Equals(windowClass, window.ClassName, StringComparison.Ordinal))
        {
            return false;
        }

        if (program.Contains('\\', StringComparison.Ordinal) || program.Contains('/', StringComparison.Ordinal))
        {
            return string.Equals(NormalizePath(program), NormalizePath(window.ProcessImagePath), StringComparison.OrdinalIgnoreCase);
        }

        var name = program.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? program[..^4] : program;
        return string.Equals(name, window.ProcessName, StringComparison.OrdinalIgnoreCase);
    }

    private static string NormalizePath(string path) => path.Replace('/', '\\').Trim();
}
