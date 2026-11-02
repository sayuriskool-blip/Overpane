namespace Overpane.Core.Geometry;

/// <summary>A rectangle expressed as fractions (0..1) of a window's size.</summary>
public readonly record struct NormalizedRect(double Left, double Top, double Right, double Bottom);

/// <summary>Crop-region math (CROP-005, CROP-006).</summary>
public static class CropMath
{
    /// <summary>Minimum crop width and height in physical pixels (CROP-006).</summary>
    public const int MinimumCropSize = 16;

    /// <summary>Expresses a window-relative crop region as fractions of the window size.</summary>
    public static NormalizedRect Normalize(PixelRect region, PixelSize windowSize)
    {
        if (windowSize.IsEmpty)
        {
            throw new ArgumentException("Window size must be non-empty.", nameof(windowSize));
        }

        return new NormalizedRect(
            (double)region.Left / windowSize.Width,
            (double)region.Top / windowSize.Height,
            (double)region.Right / windowSize.Width,
            (double)region.Bottom / windowSize.Height);
    }

    /// <summary>
    /// Converts a normalized region back to pixels for the current window size. Used to rescale the
    /// crop proportionally when the target is resized (CROP-005). The result is clamped to the window.
    /// </summary>
    public static PixelRect Denormalize(NormalizedRect region, PixelSize windowSize)
    {
        var rect = new PixelRect(
            (int)Math.Round(region.Left * windowSize.Width, MidpointRounding.AwayFromZero),
            (int)Math.Round(region.Top * windowSize.Height, MidpointRounding.AwayFromZero),
            (int)Math.Round(region.Right * windowSize.Width, MidpointRounding.AwayFromZero),
            (int)Math.Round(region.Bottom * windowSize.Height, MidpointRounding.AwayFromZero));
        return ClampToWindow(rect, windowSize);
    }

    /// <summary>
    /// Clamps a window-relative crop region so it lies inside the window and is at least
    /// <see cref="MinimumCropSize"/> in each dimension (or the whole window if the window is smaller).
    /// </summary>
    public static PixelRect ClampToWindow(PixelRect region, PixelSize windowSize)
    {
        if (windowSize.IsEmpty)
        {
            throw new ArgumentException("Window size must be non-empty.", nameof(windowSize));
        }

        var minWidth = Math.Min(MinimumCropSize, windowSize.Width);
        var minHeight = Math.Min(MinimumCropSize, windowSize.Height);

        var left = Math.Clamp(Math.Min(region.Left, region.Right), 0, windowSize.Width - minWidth);
        var top = Math.Clamp(Math.Min(region.Top, region.Bottom), 0, windowSize.Height - minHeight);
        var right = Math.Clamp(Math.Max(region.Left, region.Right), left + minWidth, windowSize.Width);
        var bottom = Math.Clamp(Math.Max(region.Top, region.Bottom), top + minHeight, windowSize.Height);

        return new PixelRect(left, top, right, bottom);
    }
}
