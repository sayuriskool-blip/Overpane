using System.Text.Json;
using System.Text.Json.Serialization;
using Overpane.Core.Hotkeys;

#pragma warning disable CA2227 // Settings collections are replaced wholesale by the JSON deserializer.

namespace Overpane.Core.Settings;

// Single source of truth for every user-facing default. Each default cites the requirement that
// fixes it; SettingsDefaultsTests asserts them. Change spec + code + test together (AGENTS.md §5).

/// <summary>Root of the persisted settings document (SHELL-072).</summary>
public sealed class OverpaneSettings
{
    /// <summary>Schema version written by this build (SHELL-074).</summary>
    public const int CurrentVersion = 1;

    public int Version { get; set; } = CurrentVersion;

    public GeneralSettings General { get; set; } = new();

    public ToolbarSettings Toolbar { get; set; } = new();

    public HotkeySettings Hotkeys { get; set; } = new();

    public AlwaysOnTopSettings AlwaysOnTop { get; set; } = new();

    public PipSettings Pip { get; set; } = new();

    public GlassSettings Glass { get; set; } = new();

    /// <summary>The ChatGPT Glass window (special build, docs/special/chatgpt-glass.md).</summary>
    public ChatGlassSettings ChatGlass { get; set; } = new();

    /// <summary>Fields written by newer builds are preserved on save (SHELL-072).</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalData { get; set; }

    /// <summary>Clamps every value into its valid range. Called after loading.</summary>
    public void Normalize()
    {
        General ??= new();
        Toolbar ??= new();
        Hotkeys ??= new();
        AlwaysOnTop ??= new();
        Pip ??= new();
        Glass ??= new();
        ChatGlass ??= new();

        General.Normalize();
        Toolbar.Normalize();
        AlwaysOnTop.Normalize();
        Pip.Normalize();
        Glass.Normalize();
        ChatGlass.Normalize();
    }
}

/// <summary>Which programs the shell processes (SHELL-050).</summary>
public enum ExclusionMode
{
    /// <summary>Process every eligible window except listed programs.</summary>
    ProcessAllExceptListed,

    /// <summary>Process only listed programs.</summary>
    ProcessOnlyListed,
}

/// <summary>General shell settings.</summary>
public sealed class GeneralSettings
{
    public bool StartWithWindows { get; set; } = true; // SHELL-090

    public bool GameModeDetection { get; set; } = true; // SHELL-055

    public ExclusionMode ExclusionMode { get; set; } = ExclusionMode.ProcessAllExceptListed; // SHELL-050

    public List<string> ExclusionList { get; set; } = []; // SHELL-050

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalData { get; set; }

    internal void Normalize() => ExclusionList ??= [];
}

/// <summary>Arrow placement along the caption (SHELL-012).</summary>
public enum ArrowPosition
{
    /// <summary>Near the left end of the caption.</summary>
    Left,

    /// <summary>Horizontally centred (default).</summary>
    Center,

    /// <summary>Near the right end of the caption, left of the caption buttons.</summary>
    Right,
}

/// <summary>Title-bar arrow and toolbar settings.</summary>
public sealed class ToolbarSettings
{
    public const int MinHoverTimeMs = 0;
    public const int MaxHoverTimeMs = 2000;
    public const int MinArrowThicknessPercent = 100;
    public const int MaxArrowThicknessPercent = 400;

    public bool Enabled { get; set; } = true; // SHELL-026

    public int HoverTimeMs { get; set; } = 500; // SHELL-020

    public ArrowPosition ArrowPosition { get; set; } = ArrowPosition.Center; // SHELL-012

    /// <summary>User-dragged arrow offset as a fraction of caption width; null = use <see cref="ArrowPosition"/> (SHELL-013).</summary>
    public double? ArrowOffsetFraction { get; set; }

    public bool DisableArrowDrag { get; set; } // SHELL-013 (default off)

    /// <summary>Arrow color as <c>#RRGGBB</c>; null = system accent color (SHELL-014).</summary>
    public string? ArrowColor { get; set; }

    public int ArrowThicknessPercent { get; set; } = 100; // SHELL-014

    public bool IntegrateWithMinimizeButton { get; set; } // SHELL-015 (default off)

    public bool ShowPipButton { get; set; } = true; // SHELL-021

    public bool ShowCropButton { get; set; } // SHELL-021 (hidden by default)

    public bool ShowAlwaysOnTopButton { get; set; } = true; // SHELL-021

    public bool ShowGlassButton { get; set; } // SHELL-021 (hidden by default)

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalData { get; set; }

    internal void Normalize()
    {
        HoverTimeMs = Math.Clamp(HoverTimeMs, MinHoverTimeMs, MaxHoverTimeMs);
        ArrowThicknessPercent = Math.Clamp(ArrowThicknessPercent, MinArrowThicknessPercent, MaxArrowThicknessPercent);
        if (ArrowOffsetFraction is { } offset)
        {
            ArrowOffsetFraction = double.IsFinite(offset) ? Math.Clamp(offset, 0.0, 1.0) : null;
        }
    }
}

/// <summary>Global hotkeys (SHELL-031). Unbound hotkeys are <see cref="KeyChord.None"/>.</summary>
public sealed class HotkeySettings
{
    private const int VkZ = 0x5A;
    private const int VkQ = 0x51;
    private const int Vk1 = 0x31;
    private const int VkC = 0x43;
    private const int VkG = 0x47;

    public KeyChord ToggleAlwaysOnTop { get; set; } = new(HotkeyModifiers.Alt, VkZ); // AOT-001

    public KeyChord DisableAlwaysOnTopForAll { get; set; } // AOT-004

    public KeyChord TogglePip { get; set; } = new(HotkeyModifiers.Alt, VkQ); // PIP-001

    public KeyChord ToggleInteract { get; set; } = new(HotkeyModifiers.Alt, Vk1); // PIP-040

    public KeyChord CropFromWindow { get; set; } // CROP-001

    public KeyChord ChooseCropRegion { get; set; } // CROP-002

    public KeyChord MinimizeAllPips { get; set; } // PIP-074

    public KeyChord MinimizeActivePip { get; set; } // PIP-070

    // CGG-004: the ChatGPT Glass build binds Glass by default (GLASS-001 leaves it unbound in the full product).
    // Ctrl+Alt+G was free on the development PC, where WindowTop and the NVIDIA overlay hold Alt+Z and Alt+1.
    public KeyChord ToggleGlass { get; set; } = new(HotkeyModifiers.Control | HotkeyModifiers.Alt, VkG);

    public KeyChord ToggleChatGlassWindow { get; set; } = new(HotkeyModifiers.Control | HotkeyModifiers.Alt, VkC); // CGG-005

    public KeyChord TemporarilyDisableToolbar { get; set; } // SHELL-026

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalData { get; set; }

    /// <summary>All bindings in <see cref="HotkeyCatalog"/> order, for registration and conflict detection.</summary>
    public IEnumerable<(HotkeyAction Action, KeyChord Chord)> All() =>
        HotkeyCatalog.All.Select(info => (info.Action, Get(info.Action)));

    /// <summary>
    /// The bindings of the actions this build implements (<see cref="HotkeyCatalog.Available"/>), in catalog order: the
    /// ones that are registered, shown in Settings and checked for conflicts.
    /// </summary>
    public IEnumerable<(HotkeyAction Action, KeyChord Chord)> Available() =>
        All().Where(binding => HotkeyCatalog.Available.Contains(binding.Action));

    /// <summary>The chord bound to <paramref name="action"/> (<see cref="KeyChord.None"/> when unbound).</summary>
    public KeyChord Get(HotkeyAction action) => action switch
    {
        HotkeyAction.ToggleAlwaysOnTop => ToggleAlwaysOnTop,
        HotkeyAction.DisableAlwaysOnTopForAll => DisableAlwaysOnTopForAll,
        HotkeyAction.TogglePip => TogglePip,
        HotkeyAction.ToggleInteract => ToggleInteract,
        HotkeyAction.CropFromWindow => CropFromWindow,
        HotkeyAction.ChooseCropRegion => ChooseCropRegion,
        HotkeyAction.MinimizeAllPips => MinimizeAllPips,
        HotkeyAction.MinimizeActivePip => MinimizeActivePip,
        HotkeyAction.ToggleGlass => ToggleGlass,
        HotkeyAction.ToggleChatGlassWindow => ToggleChatGlassWindow,
        HotkeyAction.TemporarilyDisableToolbar => TemporarilyDisableToolbar,
        _ => throw new ArgumentOutOfRangeException(nameof(action), action, "Unknown hotkey action."),
    };

    /// <summary>Binds <paramref name="chord"/> to <paramref name="action"/> (<see cref="KeyChord.None"/> unbinds).</summary>
    public void Set(HotkeyAction action, KeyChord chord)
    {
        switch (action)
        {
            case HotkeyAction.ToggleAlwaysOnTop: ToggleAlwaysOnTop = chord; break;
            case HotkeyAction.DisableAlwaysOnTopForAll: DisableAlwaysOnTopForAll = chord; break;
            case HotkeyAction.TogglePip: TogglePip = chord; break;
            case HotkeyAction.ToggleInteract: ToggleInteract = chord; break;
            case HotkeyAction.CropFromWindow: CropFromWindow = chord; break;
            case HotkeyAction.ChooseCropRegion: ChooseCropRegion = chord; break;
            case HotkeyAction.MinimizeAllPips: MinimizeAllPips = chord; break;
            case HotkeyAction.MinimizeActivePip: MinimizeActivePip = chord; break;
            case HotkeyAction.ToggleGlass: ToggleGlass = chord; break;
            case HotkeyAction.ToggleChatGlassWindow: ToggleChatGlassWindow = chord; break;
            case HotkeyAction.TemporarilyDisableToolbar: TemporarilyDisableToolbar = chord; break;
            default: throw new ArgumentOutOfRangeException(nameof(action), action, "Unknown hotkey action.");
        }
    }
}

/// <summary>Always on Top settings.</summary>
public sealed class AlwaysOnTopSettings
{
    public const int MinBorderWidthDip = 1;
    public const int MaxBorderWidthDip = 20;
    public const int MinBorderOpacityPercent = 10;
    public const int MaxBorderOpacityPercent = 100;

    public bool ShowBorder { get; set; } = true; // AOT-010

    /// <summary>Border color as <c>#RRGGBB</c> (AOT-011).</summary>
    public string BorderColor { get; set; } = "#E81123";

    public int BorderWidthDip { get; set; } = 3; // AOT-011

    public int BorderOpacityPercent { get; set; } = 100; // AOT-011

    public bool DisableWhenMaximizedByDefault { get; set; } // AOT-021 (default off)

    public bool ShowHotkeyNotification { get; set; } // AOT-005 / SHELL-033 (default off)

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalData { get; set; }

    internal void Normalize()
    {
        BorderWidthDip = Math.Clamp(BorderWidthDip, MinBorderWidthDip, MaxBorderWidthDip);
        BorderOpacityPercent = Math.Clamp(BorderOpacityPercent, MinBorderOpacityPercent, MaxBorderOpacityPercent);
        if (!ColorText.IsHexRgb(BorderColor))
        {
            BorderColor = "#E81123";
        }
    }
}

/// <summary>How crop treats the original window (CROP-007).</summary>
public enum CropVisibilityMode
{
    /// <summary>Crop the PiP view and hide the original window (default).</summary>
    HideOriginalWindow,

    /// <summary>Create an additional cropped PiP view; the original stays visible.</summary>
    AdditionalPipView,
}

/// <summary>PiP &amp; Crop settings.</summary>
public sealed class PipSettings
{
    /// <summary>PiP width in DIPs at 100% default size (research ambiguity A2).</summary>
    public const int BaseWidthDip = 320;
    public const int MinDefaultSizePercent = 25;
    public const int MaxDefaultSizePercent = 400;

    public int DefaultSizePercent { get; set; } = 100; // PIP-003

    public bool ShowOriginalWindow { get; set; } // PIP-004 (default off = original hidden)

    public bool ShowTitleBar { get; set; } = true; // PIP-011

    public bool KeepScaleRatio { get; set; } = true; // PIP-013

    public bool HoverPreview { get; set; } = true; // PIP-036

    public bool LivePreview { get; set; } = true; // PIP-037

    public bool SmartDrag { get; set; } = true; // PIP-043

    public bool ReadMode { get; set; } = true; // PIP-044

    public bool AutoMove { get; set; } // PIP-050 (default off)

    public CropVisibilityMode CropMode { get; set; } = CropVisibilityMode.HideOriginalWindow; // CROP-007

    /// <summary>Process names (without .exe) for which Interact is enabled automatically (PIP-040).</summary>
    public List<string> InteractApps { get; set; } = DefaultInteractApps();

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalData { get; set; }

    /// <summary>The reference default Interact list (research §3.2).</summary>
    public static List<string> DefaultInteractApps() =>
    [
        "chrome", "msedge", "brave", "vivaldi", "epic", "slimbrowser", "dragon", "avastbrowser",
        "firefox",
        "winword", "excel", "onenote", "powerpnt", "outlook",
        "slack", "spotify",
        "vlc", "potplayer", "potplayermini64", "notepad++",
    ];

    internal void Normalize()
    {
        DefaultSizePercent = Math.Clamp(DefaultSizePercent, MinDefaultSizePercent, MaxDefaultSizePercent);
        InteractApps ??= DefaultInteractApps();
    }
}

/// <summary>Glass ("Smart Transparency") defaults (GLASS-030, GLASS-031).</summary>
public sealed class GlassSettings
{
    public const int MaxBlurLevel = 10;

    public int BackgroundOpacityPercent { get; set; } = 25; // GLASS-030 (= background level 0.75, research A3)

    /// <summary>0 = Disabled (GLASS-041), 1..<see cref="MaxBlurLevel"/>.</summary>
    public int BlurLevel { get; set; } // GLASS-030 (default Disabled)

    public int ImagesOpacityPercent { get; set; } = 100; // GLASS-030

    public int TextOpacityPercent { get; set; } = 100; // GLASS-030

    public bool FilterImages { get; set; } = true; // GLASS-030

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalData { get; set; }

    internal void Normalize()
    {
        BackgroundOpacityPercent = Math.Clamp(BackgroundOpacityPercent, 0, 100);
        BlurLevel = Math.Clamp(BlurLevel, 0, MaxBlurLevel);
        ImagesOpacityPercent = Math.Clamp(ImagesOpacityPercent, 0, 100);
        TextOpacityPercent = Math.Clamp(TextOpacityPercent, 0, 100);
    }
}
