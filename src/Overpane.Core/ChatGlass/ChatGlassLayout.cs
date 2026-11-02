using Overpane.Core.Geometry;

namespace Overpane.Core.ChatGlass;

/// <summary>Geometry of the ChatGPT Glass window that does not depend on Windows APIs (CGG-010).</summary>
public static class ChatGlassLayout
{
    /// <summary>Default width at 100% scaling.</summary>
    public const int DefaultWidthDip = 560;

    /// <summary>Default height at 100% scaling.</summary>
    public const int DefaultHeightDip = 780;

    /// <summary>Largest share of the work area the default size may take.</summary>
    private const double MaxShareOfWorkArea = 0.9;

    /// <summary>
    /// Bounds for a first launch: the default size scaled to the monitor's DPI, shrunk to fit 90% of the work area,
    /// centered in the work area. All values are physical pixels.
    /// </summary>
    /// <param name="workArea">The monitor's work area (excluding the taskbar).</param>
    /// <param name="scale">The monitor's DPI scale (1.0 = 96 DPI).</param>
    public static PixelRect DefaultBounds(PixelRect workArea, double scale)
    {
        if (!double.IsFinite(scale) || scale <= 0)
        {
            scale = 1.0;
        }

        var width = Math.Min((int)Math.Round(DefaultWidthDip * scale), (int)(workArea.Width * MaxShareOfWorkArea));
        var height = Math.Min((int)Math.Round(DefaultHeightDip * scale), (int)(workArea.Height * MaxShareOfWorkArea));
        width = Math.Max(width, 1);
        height = Math.Max(height, 1);

        var left = workArea.Left + ((workArea.Width - width) / 2);
        var top = workArea.Top + ((workArea.Height - height) / 2);
        return PixelRect.FromOriginAndSize(left, top, width, height);
    }
}
