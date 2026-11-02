using Overpane.Core.Settings;

namespace Overpane.Core.Windows;

/// <summary>Why a window is not eligible for features and the arrow.</summary>
public enum IneligibleReason
{
    /// <summary>The window is eligible.</summary>
    None,

    /// <summary>No handle.</summary>
    Invalid,

    /// <summary>Owned by the Overpane process itself.</summary>
    OwnProcess,

    /// <summary>A child window, not a top-level root.</summary>
    NotTopLevel,

    /// <summary>Not visible.</summary>
    NotVisible,

    /// <summary>DWM-cloaked (other virtual desktop, suspended app, shell-hidden).</summary>
    Cloaked,

    /// <summary>Zero-sized window.</summary>
    ZeroSize,

    /// <summary>A Windows shell surface (desktop, taskbar, Start, Alt+Tab, …).</summary>
    ShellWindow,

    /// <summary><c>WS_EX_TOOLWINDOW</c> without <c>WS_EX_APPWINDOW</c>.</summary>
    ToolWindow,

    /// <summary><c>WS_EX_NOACTIVATE</c> without <c>WS_EX_APPWINDOW</c> (overlays, on-screen keyboards).</summary>
    NonActivating,

    /// <summary>Owned by a visible window (dialogs, palettes) and not marked <c>WS_EX_APPWINDOW</c>.</summary>
    OwnedWindow,

    /// <summary>No caption and no standard app-frame traits (menus, splash screens, popups).</summary>
    NoAppFrame,

    /// <summary>Excluded by the user's list (SHELL-050, "process all except listed").</summary>
    Excluded,

    /// <summary>Not on the user's list (SHELL-050, "process only listed").</summary>
    NotIncluded,
}

/// <summary>Result of <see cref="EligibilityRules.Evaluate"/>.</summary>
/// <param name="Reason">Why the window is ineligible, or <see cref="IneligibleReason.None"/>.</param>
public readonly record struct EligibilityResult(IneligibleReason Reason)
{
    /// <summary>The eligible result.</summary>
    public static EligibilityResult Eligible => default;

    /// <summary>True when features and the arrow may act on the window.</summary>
    public bool IsEligible => Reason == IneligibleReason.None;
}

/// <summary>
/// Decides whether a top-level window is eligible for features and the arrow (SHELL-001, SHELL-002), including the
/// user's exclusion list (SHELL-050). Pure: all inputs come from <see cref="WindowSnapshot"/> and settings.
/// </summary>
public static class EligibilityRules
{
    /// <summary>The UWP/WinUI frame host. Features act on it, not on the hosted CoreWindow (SHELL-002).</summary>
    public const string ApplicationFrameWindowClass = "ApplicationFrameWindow";

    /// <summary>
    /// Shell surfaces that are never targets. Most are also tool windows, cloaked, or caption-less, but they are listed
    /// explicitly so a future style change in Windows cannot make them eligible. The list and its evidence are in
    /// docs/agent/KNOWLEDGE.md.
    /// </summary>
    public static IReadOnlySet<string> ShellWindowClasses { get; } = new HashSet<string>(StringComparer.Ordinal)
    {
        "Progman", // desktop (Program Manager)
        "WorkerW", // desktop wallpaper/icons worker
        "Shell_TrayWnd", // primary taskbar
        "Shell_SecondaryTrayWnd", // taskbars on other monitors
        "NotifyIconOverflowWindow", // Windows 10 tray overflow
        "TopLevelWindowForOverflowXamlIsland", // Windows 11 tray overflow
        "Windows.UI.Core.CoreWindow", // Start, Search, Action Center, input hosts (UWP apps are reached via their frame)
        "XamlExplorerHostIslandWindow", // Windows 11 Alt+Tab, Task View, Snap Layouts
        "MultitaskingViewFrame", // Windows 10 Alt+Tab
        "ForegroundStaging", // Windows 11 task-switching staging window
        "TaskListThumbnailWnd", // taskbar thumbnail previews
        "Shell_InputSwitchTopLevelWindow", // input-language switcher
        "Shell_LightDismissOverlay", // light-dismiss overlay behind shell flyouts
        "EdgeUiInputTopWndClass", // shell edge-gesture input
        "EdgeUiInputWndClass", // shell edge-gesture input
        "DummyDWMListenerWindow", // explorer DWM listener
        "ThumbnailDeviceHelperWnd", // explorer thumbnail helper
    };

    /// <summary>Evaluates eligibility. Structural rules run first, then the user's exclusion settings.</summary>
    public static EligibilityResult Evaluate(WindowSnapshot window, GeneralSettings settings)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(settings);

        var structural = EvaluateStructure(window);
        if (!structural.IsEligible)
        {
            return structural;
        }

        return EvaluateExclusions(window, settings);
    }

    /// <summary>Window-type rules only (no user settings).</summary>
    public static EligibilityResult EvaluateStructure(WindowSnapshot window)
    {
        ArgumentNullException.ThrowIfNull(window);

        var appWindow = window.HasExStyle(WindowExStyles.AppWindow);
        var reason = window switch
        {
            { Handle: 0 } => IneligibleReason.Invalid,
            { IsOwnProcess: true } => IneligibleReason.OwnProcess,
            { IsRoot: false } => IneligibleReason.NotTopLevel,
            _ when window.HasStyle(WindowStyles.Child) => IneligibleReason.NotTopLevel,
            { IsVisible: false } => IneligibleReason.NotVisible,
            { IsCloaked: true } => IneligibleReason.Cloaked,
            _ when window.Bounds.IsEmpty && !window.IsMinimized => IneligibleReason.ZeroSize,
            _ when ShellWindowClasses.Contains(window.ClassName) => IneligibleReason.ShellWindow,
            _ when window.HasExStyle(WindowExStyles.ToolWindow) && !appWindow => IneligibleReason.ToolWindow,
            _ when window.HasExStyle(WindowExStyles.NoActivate) && !appWindow => IneligibleReason.NonActivating,
            { OwnerHandle: not 0, IsOwnerVisible: true } when !appWindow => IneligibleReason.OwnedWindow,
            _ when !HasAppFrame(window) => IneligibleReason.NoAppFrame,
            _ => IneligibleReason.None,
        };

        return new EligibilityResult(reason);
    }

    /// <summary>
    /// A "standard app frame": a caption, any of the usual frame controls (sizing border, system menu, min/max boxes),
    /// taskbar presence (<c>WS_EX_APPWINDOW</c>), or the UWP frame host. Custom-drawn title bars (Chromium, Electron,
    /// WinUI) keep these style bits, so they qualify; menus, tooltips and splash popups do not.
    /// </summary>
    public static bool HasAppFrame(WindowSnapshot window)
    {
        ArgumentNullException.ThrowIfNull(window);

        const uint frameControls = WindowStyles.ThickFrame | WindowStyles.SysMenu | WindowStyles.MinimizeBox | WindowStyles.MaximizeBox;
        return window.HasStyle(WindowStyles.Caption)
            || (window.Style & frameControls) != 0
            || window.HasExStyle(WindowExStyles.AppWindow)
            || string.Equals(window.ClassName, ApplicationFrameWindowClass, StringComparison.Ordinal);
    }

    private static EligibilityResult EvaluateExclusions(WindowSnapshot window, GeneralSettings settings)
    {
        var listed = ExclusionList.Matches(settings.ExclusionList, window);
        return settings.ExclusionMode switch
        {
            ExclusionMode.ProcessOnlyListed when !listed => new EligibilityResult(IneligibleReason.NotIncluded),
            ExclusionMode.ProcessAllExceptListed when listed => new EligibilityResult(IneligibleReason.Excluded),
            _ => EligibilityResult.Eligible,
        };
    }
}
