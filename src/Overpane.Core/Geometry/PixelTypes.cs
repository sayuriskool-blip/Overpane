namespace Overpane.Core.Geometry;

/// <summary>A point in physical (device) pixels.</summary>
public readonly record struct PixelPoint(int X, int Y);

/// <summary>A size in physical (device) pixels.</summary>
public readonly record struct PixelSize(int Width, int Height)
{
    /// <summary>True when either dimension is zero or negative.</summary>
    public bool IsEmpty => Width <= 0 || Height <= 0;
}

/// <summary>
/// A rectangle in physical (device) pixels with Win32 <c>RECT</c> semantics:
/// left/top inclusive, right/bottom exclusive.
/// </summary>
public readonly record struct PixelRect(int Left, int Top, int Right, int Bottom)
{
    /// <summary>Horizontal extent (<c>Right - Left</c>).</summary>
    public int Width => Right - Left;

    /// <summary>Vertical extent (<c>Bottom - Top</c>).</summary>
    public int Height => Bottom - Top;

    /// <summary>The rectangle's size.</summary>
    public PixelSize Size => new(Width, Height);

    /// <summary>True when the rectangle has no area.</summary>
    public bool IsEmpty => Width <= 0 || Height <= 0;

    /// <summary>Creates a rectangle from an origin and a size.</summary>
    public static PixelRect FromOriginAndSize(int left, int top, int width, int height) =>
        new(left, top, left + width, top + height);

    /// <summary>True when <paramref name="point"/> lies inside the rectangle (right/bottom exclusive).</summary>
    public bool Contains(PixelPoint point) =>
        point.X >= Left && point.X < Right && point.Y >= Top && point.Y < Bottom;

    /// <summary>Returns the rectangle moved by the given offset.</summary>
    public PixelRect Offset(int dx, int dy) => new(Left + dx, Top + dy, Right + dx, Bottom + dy);

    /// <summary>Returns the intersection, or an empty rectangle at the origin when they do not overlap.</summary>
    public PixelRect Intersect(PixelRect other)
    {
        var left = Math.Max(Left, other.Left);
        var top = Math.Max(Top, other.Top);
        var right = Math.Min(Right, other.Right);
        var bottom = Math.Min(Bottom, other.Bottom);
        return right > left && bottom > top ? new PixelRect(left, top, right, bottom) : default;
    }
}
