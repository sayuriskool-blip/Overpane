using System.Windows.Forms;
using Overpane.Core.Settings;
using Overpane.Core.Windows;
using Overpane.Platform.Tests.Support;
using Overpane.Platform.Windows;

namespace Overpane.Platform.Tests.Windows;

public sealed class WindowInspectorTests
{
    public WindowInspectorTests() => ShowWindowQuirk.EnsureConsumed();

    [Fact]
    public void Snapshot_reflects_a_live_top_level_window_SHELL_001()
    {
        using var window = new TestWindow("Inspector snapshot test");

        Assert.True(WindowInspector.TryInspect(window.Handle, out var snapshot));

        Assert.Equal(window.Handle, snapshot.Handle);
        Assert.Equal("Inspector snapshot test", snapshot.Title);
        Assert.StartsWith("WindowsForms", snapshot.ClassName, StringComparison.Ordinal);
        Assert.Equal((uint)Environment.ProcessId, snapshot.ProcessId);
        Assert.True(snapshot.IsOwnProcess);
        Assert.EndsWith("Overpane.Platform.Tests.exe", snapshot.ProcessImagePath, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("Overpane.Platform.Tests", snapshot.ProcessName);
        Assert.True(snapshot.IsVisible);
        Assert.True(snapshot.IsRoot);
        Assert.False(snapshot.IsCloaked);
        Assert.False(snapshot.IsMinimized);
        Assert.True(snapshot.HasStyle(WindowStyles.Caption));
        Assert.Equal(0, snapshot.OwnerHandle);
        Assert.True(snapshot.Bounds.Width > 100 && snapshot.Bounds.Height > 100);
        Assert.True(snapshot.Dpi >= 96);
    }

    [Fact]
    public void Live_app_window_is_eligible_apart_from_belonging_to_this_process_SHELL_001()
    {
        using var window = new TestWindow();
        Assert.True(WindowInspector.TryInspect(window.Handle, out var snapshot));

        Assert.Equal(IneligibleReason.OwnProcess, EligibilityRules.Evaluate(snapshot, new GeneralSettings()).Reason);
        Assert.True(EligibilityRules.Evaluate(snapshot with { IsOwnProcess = false }, new GeneralSettings()).IsEligible);
    }

    [Fact]
    public void Tool_window_is_ineligible_SHELL_001()
    {
        using var window = new TestWindow();
        var handle = window.Invoke(f =>
        {
            f.ShowInTaskbar = false; // WinForms adds WS_EX_APPWINDOW for taskbar windows, which overrides the tool style
            f.FormBorderStyle = FormBorderStyle.SizableToolWindow;
            return f.Handle; // both changes can recreate the HWND
        });

        Assert.True(WindowInspector.TryInspect(handle, out var snapshot));

        Assert.True(snapshot.HasExStyle(WindowExStyles.ToolWindow));
        Assert.False(snapshot.HasExStyle(WindowExStyles.AppWindow));
        Assert.Equal(IneligibleReason.ToolWindow, EligibilityRules.EvaluateStructure(snapshot with { IsOwnProcess = false }).Reason);
    }

    [Fact]
    public void Tool_window_with_taskbar_button_counts_as_an_app_window_SHELL_001()
    {
        using var window = new TestWindow();
        var handle = window.Invoke(f =>
        {
            f.FormBorderStyle = FormBorderStyle.SizableToolWindow; // ShowInTaskbar stays true => WS_EX_APPWINDOW
            return f.Handle;
        });

        Assert.True(WindowInspector.TryInspect(handle, out var snapshot));

        Assert.True(snapshot.HasExStyle(WindowExStyles.ToolWindow | WindowExStyles.AppWindow));
        Assert.True(EligibilityRules.EvaluateStructure(snapshot with { IsOwnProcess = false }).IsEligible);
    }

    [Fact]
    public void Hidden_window_is_ineligible()
    {
        using var window = new TestWindow(show: false);

        Assert.True(WindowInspector.TryInspect(window.Handle, out var snapshot));

        Assert.False(snapshot.IsVisible);
        Assert.Equal(IneligibleReason.NotVisible, EligibilityRules.EvaluateStructure(snapshot with { IsOwnProcess = false }).Reason);
    }

    [Fact]
    public void Minimized_window_reports_minimized_and_stays_eligible()
    {
        using var window = new TestWindow();
        window.Invoke(f => f.WindowState = FormWindowState.Minimized);

        Assert.True(WindowInspector.TryInspect(window.Handle, out var snapshot));

        Assert.True(snapshot.IsMinimized);
        Assert.True(EligibilityRules.EvaluateStructure(snapshot with { IsOwnProcess = false }).IsEligible);
    }

    [Fact]
    public void Destroyed_window_cannot_be_inspected()
    {
        nint handle;
        using (var window = new TestWindow())
        {
            handle = window.Handle;
        }

        Assert.False(WindowInspector.TryInspect(handle, out _));
        Assert.False(WindowInspector.TryInspect(0, out _));
    }

    [Fact]
    public void Process_image_path_degrades_to_null_for_unknown_process()
    {
        Assert.EndsWith(".exe", WindowInspector.TryGetProcessImagePath((uint)Environment.ProcessId), StringComparison.OrdinalIgnoreCase);
        Assert.Null(WindowInspector.TryGetProcessImagePath(0xFFFF_FFF0));
    }
}
