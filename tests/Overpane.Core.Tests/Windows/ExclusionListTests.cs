using Overpane.Core.Windows;

namespace Overpane.Core.Tests.Windows;

public sealed class ExclusionListTests
{
    private static readonly WindowSnapshot Chrome = new()
    {
        Handle = 0x10,
        ClassName = "Chrome_WidgetWin_1",
        ProcessImagePath = @"C:\Program Files\Google\Chrome\Application\chrome.exe",
    };

    [Theory]
    [InlineData("chrome", true)]
    [InlineData("Chrome", true)]
    [InlineData("CHROME.EXE", true)]
    [InlineData("  chrome.exe  ", true)]
    [InlineData("chrom", false)]
    [InlineData("chrome.exe.bak", false)]
    [InlineData(@"C:\Program Files\Google\Chrome\Application\chrome.exe", true)]
    [InlineData(@"c:\program files\google\chrome\application\CHROME.exe", true)]
    [InlineData("C:/Program Files/Google/Chrome/Application/chrome.exe", true)]
    [InlineData(@"D:\Other\chrome.exe", false)]
    [InlineData("chrome|Chrome_WidgetWin_1", true)]
    [InlineData("chrome | Chrome_WidgetWin_1 ", true)]
    [InlineData("chrome|Chrome_WidgetWin_0", false)]
    [InlineData("chrome|chrome_widgetwin_1", false)] // class names compare case-sensitively, as in Win32
    [InlineData("|Chrome_WidgetWin_1", false)] // a class alone is not a program
    [InlineData("chrome|", true)] // empty class part = any class
    [InlineData("", false)]
    [InlineData("   ", false)]
    public void Entry_matching_SHELL_050(string entry, bool expected)
    {
        Assert.Equal(expected, ExclusionList.EntryMatches(entry, Chrome));
    }

    [Fact]
    public void Unknown_process_never_matches()
    {
        var protectedWindow = Chrome with { ProcessImagePath = null };

        Assert.Null(protectedWindow.ProcessName);
        Assert.False(ExclusionList.EntryMatches("chrome", protectedWindow));
    }

    [Fact]
    public void List_matches_when_any_entry_matches()
    {
        Assert.True(ExclusionList.Matches(["notepad", "", "chrome.exe"], Chrome));
        Assert.False(ExclusionList.Matches(["notepad", "obs64"], Chrome));
        Assert.False(ExclusionList.Matches([], Chrome));
        Assert.False(ExclusionList.Matches(null, Chrome));
    }
}
