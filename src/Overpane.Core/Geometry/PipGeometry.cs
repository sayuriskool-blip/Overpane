namespace Overpane.Core.Geometry;

/// <summary>Geometry used by PiP views: aspect-ratio fitting and point mapping between view and source.</summary>
public static class PipGeometry
{
    /// <summary>
    /// Height that preserves the aspect ratio of <paramref name="source"/> at the given width (PIP-003, PIP-013).
    /// </summary>
    public static int HeightForWidth(PixelSize source, int width)
    {
        if (source.IsEmpty)
        {
            throw new ArgumentException("Source size must be non-empty.", nameof(source));
        }

        return Math.Max(1, (int)Math.Round((double)width * source.Height / source.Width, MidpointRounding.AwayFromZero));
    }

    /// <summary>
    /// Largest rectangle with the aspect ratio of <paramref name="source"/> that fits inside
    /// <paramref name="bounds"/>, centred (letterbox / pillarbox). Content is never distorted (PIP-014).
    /// </summary>
    public static PixelRect Letterbox(PixelSize source, PixelRect bounds)
    {
        if (source.IsEmpty || bounds.IsEmpty)
        {
            return default;
        }

        var scale = Math.Min((double)bounds.Width / source.Width, (double)bounds.Height / source.Height);
        var width = Math.Max(1, (int)Math.Round(source.Width * scale, MidpointRounding.AwayFromZero));
        var height = Math.Max(1, (int)Math.Round(source.Height * scale, MidpointRounding.AwayFromZero));
        var left = bounds.Left + ((bounds.Width - width) / 2);
        var top = bounds.Top + ((bounds.Height - height) / 2);
        return PixelRect.FromOriginAndSize(left, top, width, height);
    }

    /// <summary>
    /// Maps a point inside the PiP thumbnail <paramref name="destination"/> to the corresponding pixel of
    /// <paramref name="sourceRegion"/> in the target window (PIP-041). The result is clamped to the region.
    /// </summary>
    public static PixelPoint MapToSource(PixelPoint destinationPoint, PixelRect destination, PixelRect sourceRegion)
    {
        if (destination.IsEmpty || sourceRegion.IsEmpty)
        {
            throw new ArgumentException("Destination and source region must be non-empty.");
        }

        var x = sourceRegion.Left + Math.Floor((destinationPoint.X - destination.Left + 0.5) * sourceRegion.Width / destination.Width);
        var y = sourceRegion.Top + Math.Floor((destinationPoint.Y - destination.Top + 0.5) * sourceRegion.Height / destination.Height);
        return new PixelPoint(
            (int)Math.Clamp(x, sourceRegion.Left, sourceRegion.Right - 1),
            (int)Math.Clamp(y, sourceRegion.Top, sourceRegion.Bottom - 1));
    }

    /// <summary>
    /// Maps a pixel of <paramref name="sourceRegion"/> to the corresponding point in the PiP thumbnail
    /// <paramref name="destination"/>. Inverse of <see cref="MapToSource"/> up to rounding.
    /// </summary>
    public static PixelPoint MapToDestination(PixelPoint sourcePoint, PixelRect sourceRegion, PixelRect destination)
    {
        if (destination.IsEmpty || sourceRegion.IsEmpty)
        {
            throw new ArgumentException("Destination and source region must be non-empty.");
        }

        var x = destination.Left + Math.Floor((sourcePoint.X - sourceRegion.Left + 0.5) * destination.Width / sourceRegion.Width);
        var y = destination.Top + Math.Floor((sourcePoint.Y - sourceRegion.Top + 0.5) * destination.Height / sourceRegion.Height);
        return new PixelPoint(
            (int)Math.Clamp(x, destination.Left, destination.Right - 1),
            (int)Math.Clamp(y, destination.Top, destination.Bottom - 1));
    }
}
