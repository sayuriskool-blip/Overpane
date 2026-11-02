namespace Overpane.Core.Startup;

/// <summary>
/// Every file location the app uses. Installed: roaming data in <c>%APPDATA%\OverpaneChatGlass</c>, machine-local data
/// in <c>%LOCALAPPDATA%\OverpaneChatGlass</c>. Portable (a <c>portable.flag</c> file next to the exe): both under
/// <c>data\</c> next to the exe (SHELL-072). The ChatGPT Glass build uses its own folder so it never shares settings or
/// the window journal with a full Overpane build running alongside (CGG-015).
/// </summary>
/// <param name="RoamingDirectory">Settings that follow the user.</param>
/// <param name="LocalDirectory">Machine-specific state: logs, journal, crash reports.</param>
public sealed record AppPaths(string RoamingDirectory, string LocalDirectory)
{
    /// <summary>Marker file that switches the app to portable mode.</summary>
    public const string PortableFlagFileName = "portable.flag";

    /// <summary>Folder name under the per-user app-data roots (CGG-015).</summary>
    public const string AppFolderName = "OverpaneChatGlass";

    /// <summary>User settings (SHELL-072).</summary>
    public string SettingsFile => Path.Combine(RoamingDirectory, "settings.json");

    /// <summary>Rolling log files (NFR-010).</summary>
    public string LogDirectory => Path.Combine(LocalDirectory, "logs");

    /// <summary>Crash reports written by the global exception handler (SHELL-083).</summary>
    public string CrashReportDirectory => Path.Combine(LocalDirectory, "crash");

    /// <summary>Write-ahead window-state journal (SHELL-080, ADR-0005).</summary>
    public string JournalFile => Path.Combine(LocalDirectory, "journal.json");

    /// <summary>
    /// Written by the main process when it exits cleanly; the watchdog treats a missing marker as a crash (SHELL-081).
    /// </summary>
    public string CleanShutdownMarkerFile => Path.Combine(LocalDirectory, "clean-shutdown");

    /// <summary>WebView2 profile of the ChatGPT Glass window: cookies, sign-in, cache (CGG-013).</summary>
    public string WebViewDataDirectory => Path.Combine(LocalDirectory, "WebView2");

    /// <summary>Optional stylesheet appended to the glass stylesheet and reloaded when it changes (CGG-012).</summary>
    public string UserStyleSheetFile => Path.Combine(RoamingDirectory, "glass.user.css");

    /// <summary>Resolves paths for the current user, honoring portable mode.</summary>
    /// <param name="executableDirectory">Directory containing the running exe.</param>
    public static AppPaths Resolve(string executableDirectory)
    {
        if (File.Exists(Path.Combine(executableDirectory, PortableFlagFileName)))
        {
            var data = Path.Combine(executableDirectory, "data");
            return new AppPaths(data, data);
        }

        return new AppPaths(
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), AppFolderName),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppFolderName));
    }
}
