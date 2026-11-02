using Overpane.Core.Startup;

namespace Overpane.Core.Tests.Startup;

public sealed class AppPathsTests
{
    [Fact]
    public void Installed_mode_uses_roaming_and_local_appdata_SHELL_072()
    {
        using var exeDir = new TempDirectory();

        var paths = AppPaths.Resolve(exeDir.Path);

        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        Assert.Equal(Path.Combine(appData, "OverpaneChatGlass", "settings.json"), paths.SettingsFile);
        Assert.Equal(Path.Combine(localAppData, "OverpaneChatGlass", "journal.json"), paths.JournalFile);
        Assert.Equal(Path.Combine(localAppData, "OverpaneChatGlass", "logs"), paths.LogDirectory);
        Assert.Equal(Path.Combine(localAppData, "OverpaneChatGlass", "WebView2"), paths.WebViewDataDirectory);
        Assert.Equal(Path.Combine(appData, "OverpaneChatGlass", "glass.user.css"), paths.UserStyleSheetFile);
    }

    [Fact]
    public void Portable_flag_keeps_all_data_next_to_the_exe_SHELL_072()
    {
        using var exeDir = new TempDirectory();
        File.WriteAllText(exeDir.Combine(AppPaths.PortableFlagFileName), string.Empty);

        var paths = AppPaths.Resolve(exeDir.Path);

        Assert.Equal(exeDir.Combine("data", "settings.json"), paths.SettingsFile);
        Assert.Equal(exeDir.Combine("data", "journal.json"), paths.JournalFile);
        Assert.Equal(exeDir.Combine("data", "crash"), paths.CrashReportDirectory);
        Assert.Equal(exeDir.Combine("data", "clean-shutdown"), paths.CleanShutdownMarkerFile);
        Assert.Equal(exeDir.Combine("data", "WebView2"), paths.WebViewDataDirectory);
        Assert.Equal(exeDir.Combine("data", "glass.user.css"), paths.UserStyleSheetFile);
    }
}
