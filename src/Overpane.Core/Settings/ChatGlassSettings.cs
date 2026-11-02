using System.Text.Json;
using System.Text.Json.Serialization;

namespace Overpane.Core.Settings;

// ChatGPT Glass special build (docs/special/chatgpt-glass.md). Defaults cite CGG-xxx IDs from that document and are
// asserted by SettingsDefaultsTests, like every other default (AGENTS.md §5).

/// <summary>Color scheme the ChatGPT page is asked to use (CGG-008).</summary>
public enum ChatGlassTheme
{
    /// <summary>Dark page: light text, which reads best over most desktops (default).</summary>
    Dark,

    /// <summary>Follow the Windows app theme.</summary>
    System,

    /// <summary>Light page: dark text.</summary>
    Light,
}

/// <summary>Settings of the ChatGPT Glass window.</summary>
public sealed class ChatGlassSettings
{
    public const int MaxBackgroundDimPercent = 90;
    public const int MinZoomPercent = 25;
    public const int MaxZoomPercent = 500;

    public bool GlassEnabled { get; set; } = true; // CGG-004 (remembered; on for a fresh install)

    /// <summary>Black tint behind the page while glass is on; 0 = fully clear.</summary>
    public int BackgroundDimPercent { get; set; } // CGG-007 (default 0)

    public bool TextHalo { get; set; } = true; // CGG-006

    public ChatGlassTheme Theme { get; set; } = ChatGlassTheme.Dark; // CGG-008

    public bool KeepOnTop { get; set; } // CGG-009 (default off)

    public int ZoomPercent { get; set; } = 100; // CGG-010

    /// <summary>Last window placement; null until the window has been closed once (CGG-010).</summary>
    public ChatGlassPlacement? Placement { get; set; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalData { get; set; }

    internal void Normalize()
    {
        BackgroundDimPercent = Math.Clamp(BackgroundDimPercent, 0, MaxBackgroundDimPercent);
        ZoomPercent = Math.Clamp(ZoomPercent, MinZoomPercent, MaxZoomPercent);
        if (!Enum.IsDefined(Theme))
        {
            Theme = ChatGlassTheme.Dark;
        }

        if (Placement is not null && !Placement.IsPlausible)
        {
            Placement = null;
        }
    }
}

/// <summary>
/// Restored-state bounds of the ChatGPT Glass window in physical pixels, as Win32 <c>WINDOWPLACEMENT</c> reports them
/// (workspace coordinates), plus whether it was maximized (CGG-010).
/// </summary>
public sealed class ChatGlassPlacement
{
    /// <summary>Smallest restored size accepted from disk, in physical pixels.</summary>
    public const int MinSize = 200;

    /// <summary>Largest restored size or coordinate magnitude accepted from disk, in physical pixels.</summary>
    public const int MaxExtent = 32000;

    public int Left { get; set; }

    public int Top { get; set; }

    public int Width { get; set; }

    public int Height { get; set; }

    public bool Maximized { get; set; }

    /// <summary>
    /// False for values no real window could have, e.g. a hand-edited file. Being off-screen is fine: Windows moves a
    /// restored window back onto a monitor.
    /// </summary>
    [JsonIgnore]
    public bool IsPlausible =>
        Width is >= MinSize and <= MaxExtent &&
        Height is >= MinSize and <= MaxExtent &&
        Math.Abs((long)Left) <= MaxExtent &&
        Math.Abs((long)Top) <= MaxExtent;
}
