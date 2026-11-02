using Overpane.Core.Geometry;
using Overpane.Core.Settings;
using Overpane.Core.Windows;

namespace Overpane.Core.Tests.Windows;

public sealed class EligibilityRulesTests
{
    private const uint OverlappedWindow = WindowStyles.Caption | WindowStyles.SysMenu | WindowStyles.ThickFrame |
        WindowStyles.MinimizeBox | WindowStyles.MaximizeBox | WindowStyles.Visible;

    /// <summary>A typical app window (Notepad-like); each case modifies one aspect.</summary>
    private static WindowSnapshot AppWindow() => new()
    {
        Handle = 0x1234,
        ClassName = "Notepad",
        Title = "Untitled - Notepad",
        ProcessId = 4321,
        ProcessImagePath = @"C:\Windows\System32\notepad.exe",
        Style = OverlappedWindow,
        ExStyle = 0x100, // WS_EX_WINDOWEDGE
        IsVisible = true,
        IsRoot = true,
        Bounds = PixelRect.FromOriginAndSize(100, 100, 800, 600),
        Dpi = 96,
    };

    public static TheoryData<string, Func<WindowSnapshot, WindowSnapshot>, IneligibleReason> StructuralCases => new()
    {
        { "plain app window", w => w, IneligibleReason.None },
        { "no handle", w => w with { Handle = 0 }, IneligibleReason.Invalid },
        { "own process", w => w with { IsOwnProcess = true }, IneligibleReason.OwnProcess },
        { "child window", w => w with { IsRoot = false }, IneligibleReason.NotTopLevel },
        { "WS_CHILD style", w => w with { Style = w.Style | WindowStyles.Child }, IneligibleReason.NotTopLevel },
        { "hidden", w => w with { IsVisible = false }, IneligibleReason.NotVisible },
        { "cloaked (other desktop)", w => w with { IsCloaked = true }, IneligibleReason.Cloaked },
        { "zero size", w => w with { Bounds = default }, IneligibleReason.ZeroSize },
        { "minimized keeps eligibility", w => w with { IsMinimized = true }, IneligibleReason.None },
        { "minimized with empty bounds", w => w with { IsMinimized = true, Bounds = default }, IneligibleReason.None },
        { "maximized", w => w with { IsMaximized = true }, IneligibleReason.None },
        { "desktop", w => w with { ClassName = "Progman" }, IneligibleReason.ShellWindow },
        { "wallpaper worker", w => w with { ClassName = "WorkerW" }, IneligibleReason.ShellWindow },
        { "taskbar", w => w with { ClassName = "Shell_TrayWnd" }, IneligibleReason.ShellWindow },
        { "secondary taskbar", w => w with { ClassName = "Shell_SecondaryTrayWnd" }, IneligibleReason.ShellWindow },
        { "Start/Search host", w => w with { ClassName = "Windows.UI.Core.CoreWindow" }, IneligibleReason.ShellWindow },
        { "Win11 Alt+Tab", w => w with { ClassName = "XamlExplorerHostIslandWindow" }, IneligibleReason.ShellWindow },
        { "Win10 Alt+Tab", w => w with { ClassName = "MultitaskingViewFrame" }, IneligibleReason.ShellWindow },
        { "tool window", w => w with { ExStyle = WindowExStyles.ToolWindow }, IneligibleReason.ToolWindow },
        { "tool window with taskbar button", w => w with { ExStyle = WindowExStyles.ToolWindow | WindowExStyles.AppWindow }, IneligibleReason.None },
        { "non-activating overlay", w => w with { ExStyle = WindowExStyles.NoActivate | WindowExStyles.Layered }, IneligibleReason.NonActivating },
        { "non-activating app window", w => w with { ExStyle = WindowExStyles.NoActivate | WindowExStyles.AppWindow }, IneligibleReason.None },
        { "dialog owned by visible window", w => w with { OwnerHandle = 0x99, IsOwnerVisible = true }, IneligibleReason.OwnedWindow },
        { "main window owned by hidden app window", w => w with { OwnerHandle = 0x99, IsOwnerVisible = false }, IneligibleReason.None },
        { "owned window with taskbar button", w => w with { OwnerHandle = 0x99, IsOwnerVisible = true, ExStyle = WindowExStyles.AppWindow }, IneligibleReason.None },
        { "caption-less popup (menu/splash)", w => w with { Style = WindowStyles.Popup | WindowStyles.Visible }, IneligibleReason.NoAppFrame },
        { "frameless resizable app (Electron)", w => w with { Style = WindowStyles.Popup | WindowStyles.ThickFrame | WindowStyles.MinimizeBox }, IneligibleReason.None },
        { "popup with taskbar button", w => w with { Style = WindowStyles.Popup, ExStyle = WindowExStyles.AppWindow }, IneligibleReason.None },
        { "UWP frame host SHELL-002", w => w with { ClassName = "ApplicationFrameWindow", Style = WindowStyles.Popup }, IneligibleReason.None },
    };

    [Theory]
    [MemberData(nameof(StructuralCases))]
    public void Structural_rules_SHELL_001_002(string scenario, Func<WindowSnapshot, WindowSnapshot> modify, IneligibleReason expected)
    {
        var result = EligibilityRules.Evaluate(modify(AppWindow()), new GeneralSettings());

        Assert.True(expected == result.Reason, $"{scenario}: expected {expected}, got {result.Reason}");
        Assert.Equal(expected == IneligibleReason.None, result.IsEligible);
    }

    [Fact]
    public void Shell_checks_win_over_style_checks_so_the_reason_is_specific()
    {
        var taskbar = AppWindow() with { ClassName = "Shell_TrayWnd", ExStyle = WindowExStyles.ToolWindow };

        Assert.Equal(IneligibleReason.ShellWindow, EligibilityRules.Evaluate(taskbar, new GeneralSettings()).Reason);
    }

    [Fact]
    public void Excluded_program_is_ineligible_in_process_all_mode_SHELL_050()
    {
        var settings = new GeneralSettings { ExclusionList = ["notepad"] };

        Assert.Equal(IneligibleReason.Excluded, EligibilityRules.Evaluate(AppWindow(), settings).Reason);
    }

    [Fact]
    public void Unlisted_program_is_ineligible_in_process_only_listed_mode_SHELL_050()
    {
        Assert.Equal(IneligibleReason.NotIncluded, EligibilityRules.Evaluate(AppWindow(), OnlyListed("chrome")).Reason);
        Assert.True(EligibilityRules.Evaluate(AppWindow(), OnlyListed("notepad")).IsEligible);
    }

    [Fact]
    public void Process_only_listed_with_empty_list_processes_nothing_without_errors_ref_275()
    {
        var settings = new GeneralSettings { ExclusionMode = ExclusionMode.ProcessOnlyListed, ExclusionList = [] };

        Assert.Equal(IneligibleReason.NotIncluded, EligibilityRules.Evaluate(AppWindow(), settings).Reason);
    }

    [Fact]
    public void Structural_rules_run_before_exclusions()
    {
        var settings = new GeneralSettings { ExclusionList = ["notepad"] };

        Assert.Equal(IneligibleReason.NotVisible, EligibilityRules.Evaluate(AppWindow() with { IsVisible = false }, settings).Reason);
    }

    private static GeneralSettings OnlyListed(string entry) => new()
    {
        ExclusionMode = ExclusionMode.ProcessOnlyListed,
        ExclusionList = [entry],
    };
}
