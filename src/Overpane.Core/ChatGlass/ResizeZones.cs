namespace Overpane.Core.ChatGlass;

/// <summary>Which resize handle a point of the window is (CGG-027).</summary>
public enum ResizeZone
{
    /// <summary>Not a resize handle: caption or page.</summary>
    None,
    Left,
    Right,
    Top,
    Bottom,
    TopLeft,
    TopRight,
    BottomLeft,
    BottomRight,
}

/// <summary>
/// Resize hit-testing for the frameless ChatGPT Glass window (CGG-027): an invisible band along every edge, and corner
/// handles that extend further along both adjacent edges than the band is deep, so diagonal resizing is easy to grab.
/// </summary>
public static class ResizeZones
{
    /// <summary>Depth of the resize band along every edge, at 100% scaling.</summary>
    public const int EdgeDip = 14;

    /// <summary>How far a corner handle reaches along each adjacent edge, at 100% scaling.</summary>
    public const int CornerDip = 28;

    /// <summary>
    /// Classifies a point given relative to the window's top-left corner, in physical pixels. A point is a corner when
    /// it lies in one edge band within <paramref name="corner"/> of the adjacent edge, or within <paramref name="edge"/>
    /// of both edges.
    /// </summary>
    /// <param name="x">Horizontal offset from the window's left edge.</param>
    /// <param name="y">Vertical offset from the window's top edge.</param>
    /// <param name="width">Window width.</param>
    /// <param name="height">Window height.</param>
    /// <param name="edge">Edge band depth (scaled <see cref="EdgeDip"/>).</param>
    /// <param name="corner">Corner reach (scaled <see cref="CornerDip"/>); at least <paramref name="edge"/>.</param>
    public static ResizeZone Classify(int x, int y, int width, int height, int edge, int corner)
    {
        if (width <= 0 || height <= 0 || edge <= 0 || x < 0 || y < 0 || x >= width || y >= height)
        {
            return ResizeZone.None;
        }

        corner = Math.Max(corner, edge);

        // On a tiny window the bands would overlap; keep at least a third of each dimension for the window itself.
        edge = Math.Min(edge, Math.Max(1, Math.Min(width, height) / 3));
        corner = Math.Min(corner, Math.Max(edge, Math.Min(width, height) / 2));

        var left = x < edge;
        var right = x >= width - edge;
        var top = y < edge;
        var bottom = y >= height - edge;
        var nearLeft = x < corner;
        var nearRight = x >= width - corner;
        var nearTop = y < corner;
        var nearBottom = y >= height - corner;

        if ((top && nearLeft) || (left && nearTop))
        {
            return ResizeZone.TopLeft;
        }

        if ((top && nearRight) || (right && nearTop))
        {
            return ResizeZone.TopRight;
        }

        if ((bottom && nearLeft) || (left && nearBottom))
        {
            return ResizeZone.BottomLeft;
        }

        if ((bottom && nearRight) || (right && nearBottom))
        {
            return ResizeZone.BottomRight;
        }

        if (left)
        {
            return ResizeZone.Left;
        }

        if (right)
        {
            return ResizeZone.Right;
        }

        if (top)
        {
            return ResizeZone.Top;
        }

        return bottom ? ResizeZone.Bottom : ResizeZone.None;
    }
}
