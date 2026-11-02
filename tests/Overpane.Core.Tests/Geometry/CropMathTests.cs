using Overpane.Core.Geometry;

namespace Overpane.Core.Tests.Geometry;

public sealed class CropMathTests
{
    [Fact]
    public void Normalize_then_denormalize_at_same_size_is_identity_CROP_005()
    {
        var window = new PixelSize(1280, 720);
        var region = new PixelRect(100, 50, 740, 410);

        Assert.Equal(region, CropMath.Denormalize(CropMath.Normalize(region, window), window));
    }

    [Fact]
    public void Denormalize_rescales_proportionally_when_window_resizes_CROP_005()
    {
        var normalized = CropMath.Normalize(new PixelRect(100, 50, 740, 410), new PixelSize(1280, 720));

        Assert.Equal(new PixelRect(200, 100, 1480, 820), CropMath.Denormalize(normalized, new PixelSize(2560, 1440)));
    }

    [Fact]
    public void ClampToWindow_keeps_region_inside_window_CROP_005()
    {
        Assert.Equal(new PixelRect(0, 0, 800, 600), CropMath.ClampToWindow(new PixelRect(-50, -10, 900, 700), new PixelSize(800, 600)));
    }

    [Fact]
    public void ClampToWindow_enforces_minimum_size_CROP_006()
    {
        var clamped = CropMath.ClampToWindow(new PixelRect(10, 10, 12, 11), new PixelSize(800, 600));

        Assert.Equal(CropMath.MinimumCropSize, clamped.Width);
        Assert.Equal(CropMath.MinimumCropSize, clamped.Height);
    }

    [Fact]
    public void ClampToWindow_normalizes_inverted_selection_from_right_to_left_drag()
    {
        Assert.Equal(new PixelRect(100, 100, 300, 200), CropMath.ClampToWindow(new PixelRect(300, 200, 100, 100), new PixelSize(800, 600)));
    }

    [Fact]
    public void ClampToWindow_minimum_region_at_far_corner_stays_inside_window()
    {
        var clamped = CropMath.ClampToWindow(new PixelRect(799, 599, 800, 600), new PixelSize(800, 600));

        Assert.Equal(new PixelRect(784, 584, 800, 600), clamped);
    }
}
