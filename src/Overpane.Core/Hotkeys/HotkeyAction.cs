using Overpane.Core.ChatGlass;

namespace Overpane.Core.Hotkeys;

/// <summary>Every action that can be bound to a global hotkey (SHELL-031). One per <c>HotkeySettings</c> property.</summary>
public enum HotkeyAction
{
    /// <summary>Toggle Always on Top for the foreground window (AOT-001).</summary>
    ToggleAlwaysOnTop,

    /// <summary>Remove Always on Top from every window Overpane pinned (AOT-004).</summary>
    DisableAlwaysOnTopForAll,

    /// <summary>Toggle PiP for the foreground window (PIP-001).</summary>
    TogglePip,

    /// <summary>Toggle Interact on the foreground PiP view (PIP-040).</summary>
    ToggleInteract,

    /// <summary>Crop the foreground window into a PiP view (CROP-001).</summary>
    CropFromWindow,

    /// <summary>Choose a new crop region for the foreground PiP view (CROP-002).</summary>
    ChooseCropRegion,

    /// <summary>Minimize every PiP view to the taskbar (PIP-074).</summary>
    MinimizeAllPips,

    /// <summary>Minimize the active PiP view to the taskbar (PIP-070).</summary>
    MinimizeActivePip,

    /// <summary>Toggle Glass Mode for the foreground window (GLASS-001).</summary>
    ToggleGlass,

    /// <summary>Hide the title-bar arrow until pressed again (SHELL-026).</summary>
    TemporarilyDisableToolbar,

    /// <summary>Show or hide the ChatGPT Glass window (CGG-005, special build).</summary>
    ToggleChatGlassWindow,
}

/// <summary>Feature group a hotkey belongs to; the Hotkeys settings page is grouped by these (SHELL-032).</summary>
public enum HotkeyGroup
{
    /// <summary>Always on Top.</summary>
    AlwaysOnTop,

    /// <summary>Picture in Picture and Crop.</summary>
    PipAndCrop,

    /// <summary>Glass Mode.</summary>
    Glass,

    /// <summary>Title-bar arrow and toolbar.</summary>
    Toolbar,
}

/// <summary>Display metadata for one hotkey action.</summary>
/// <param name="Action">The action.</param>
/// <param name="Group">Feature group shown as a section header.</param>
/// <param name="Name">Short label.</param>
/// <param name="Description">One-line explanation.</param>
public sealed record HotkeyActionInfo(HotkeyAction Action, HotkeyGroup Group, string Name, string Description);

/// <summary>Ordered catalog of hotkey actions with their display metadata.</summary>
public static class HotkeyCatalog
{
    /// <summary>All actions in display order (grouped by feature).</summary>
    public static IReadOnlyList<HotkeyActionInfo> All { get; } =
    [
        new(HotkeyAction.ToggleAlwaysOnTop, HotkeyGroup.AlwaysOnTop,
            "Toggle Always on Top", "Keep the active window above all others, or release it."),
        new(HotkeyAction.DisableAlwaysOnTopForAll, HotkeyGroup.AlwaysOnTop,
            "Release all pinned windows", "Turn Always on Top off for every window Overpane pinned."),

        new(HotkeyAction.TogglePip, HotkeyGroup.PipAndCrop,
            "Toggle Picture in Picture", "Turn the active window into a floating live view, or restore it."),
        new(HotkeyAction.ToggleInteract, HotkeyGroup.PipAndCrop,
            "Toggle Interact", "Control the window with mouse and keyboard through its PiP view."),
        new(HotkeyAction.CropFromWindow, HotkeyGroup.PipAndCrop,
            "Crop window", "Select a region of the active window and show only that region in a PiP view."),
        new(HotkeyAction.ChooseCropRegion, HotkeyGroup.PipAndCrop,
            "Change crop region", "Pick a new region for the active PiP view."),
        new(HotkeyAction.MinimizeAllPips, HotkeyGroup.PipAndCrop,
            "Minimize all PiP views", "Send every PiP view to the taskbar, keeping them ready to restore."),
        new(HotkeyAction.MinimizeActivePip, HotkeyGroup.PipAndCrop,
            "Minimize active PiP view", "Send the active PiP view to the taskbar."),

        new(HotkeyAction.ToggleGlass, HotkeyGroup.Glass,
            "Toggle Glass Mode", $"Make the {ChatGlassBranding.ProductName} window's background see-through while keeping text readable."),
        new(HotkeyAction.ToggleChatGlassWindow, HotkeyGroup.Glass,
            $"Show or hide {ChatGlassBranding.ProductName}", $"Bring the {ChatGlassBranding.ProductName} window forward, or hide it when it is already in front."),

        new(HotkeyAction.TemporarilyDisableToolbar, HotkeyGroup.Toolbar,
            "Hide the toolbar arrow", "Hide the title-bar arrow until you press this shortcut again."),
    ];

    /// <summary>
    /// Actions this build implements. Only these are registered and listed in Settings, so unimplemented features never
    /// claim a global shortcut that other apps need (special build: ChatGPT Glass only).
    /// </summary>
    public static IReadOnlySet<HotkeyAction> Available { get; } =
        new HashSet<HotkeyAction> { HotkeyAction.ToggleGlass, HotkeyAction.ToggleChatGlassWindow };

    /// <summary>Metadata for <paramref name="action"/>.</summary>
    public static HotkeyActionInfo Get(HotkeyAction action) =>
        All.FirstOrDefault(info => info.Action == action)
        ?? throw new ArgumentOutOfRangeException(nameof(action), action, "Unknown hotkey action.");

    /// <summary>Section title for a feature group.</summary>
    public static string GroupTitle(HotkeyGroup group) => group switch
    {
        HotkeyGroup.AlwaysOnTop => "Always on Top",
        HotkeyGroup.PipAndCrop => "Picture in Picture & Crop",
        HotkeyGroup.Glass => "Glass Mode",
        HotkeyGroup.Toolbar => "Toolbar",
        _ => throw new ArgumentOutOfRangeException(nameof(group), group, "Unknown hotkey group."),
    };
}
