using Overpane.Core.Geometry;

namespace Overpane.Core.Tests.Geometry;

public sealed class PipGeometryTests
{
    [Theory]
    [InlineData(1920, 1080, 320, 180)]
    [InlineData(1000, 1000, 320, 320)]
    [InlineData(800, 1200, 320, 480)]
    public void HeightForWidth_preserves_aspect_ratio_PIP_003(int sourceWidth, int sourceHeight, int width, int expectedHeight)
    {
        Assert.Equal(expectedHeight, PipGeometry.HeightForWidth(new PixelSize(sourceWidth, sourceHeight), width));
    }

    [Fact]
    public void Letterbox_pillarboxes_tall_source_inside_wide_bounds_PIP_014()
    {
        var fitted = PipGeometry.Letterbox(new PixelSize(100, 200), PixelRect.FromOriginAndSize(0, 0, 400, 200));

        Assert.Equal(PixelRect.FromOriginAndSize(150, 0, 100, 200), fitted);
    }

    [Fact]
    public void Letterbox_letterboxes_wide_source_inside_tall_bounds_PIP_014()
    {
        var fitted = PipGeometry.Letterbox(new PixelSize(1600, 900), PixelRect.FromOriginAndSize(10, 20, 320, 400));

        Assert.Equal(PixelRect.FromOriginAndSize(10, 130, 320, 180), fitted);
    }

    [Fact]
    public void MapToSource_is_identity_at_equal_sizes()
    {
        var destination = PixelRect.FromOriginAndSize(0, 0, 300, 200);
        var source = PixelRect.FromOriginAndSize(0, 0, 300, 200);

        Assert.Equal(new PixelPoint(123, 45), PipGeometry.MapToSource(new PixelPoint(123, 45), destination, source));
    }

    [Fact]
    public void MapToSource_scales_and_offsets_into_crop_region_PIP_041()
    {
        // A 200x100 view showing the 400x200 crop region that starts at (50, 30) in the source window.
        var destination = PixelRect.FromOriginAndSize(0, 24, 200, 100); // below a 24px title bar
        var cropRegion = PixelRect.FromOriginAndSize(50, 30, 400, 200);

        Assert.Equal(new PixelPoint(51, 31), PipGeometry.MapToSource(new PixelPoint(0, 24), destination, cropRegion));
        Assert.Equal(new PixelPoint(251, 131), PipGeometry.MapToSource(new PixelPoint(100, 74), destination, cropRegion));
        Assert.Equal(new PixelPoint(449, 229), PipGeometry.MapToSource(new PixelPoint(199, 123), destination, cropRegion));
    }

    [Fact]
    public void MapToSource_clamps_points_outside_destination()
    {
        var destination = PixelRect.FromOriginAndSize(0, 0, 100, 100);
        var source = PixelRect.FromOriginAndSize(0, 0, 200, 200);

        Assert.Equal(new PixelPoint(199, 0), PipGeometry.MapToSource(new PixelPoint(500, -20), destination, source));
    }

    [Fact]
    public void MapToDestination_round_trips_MapToSource()
    {
        var destination = PixelRect.FromOriginAndSize(0, 0, 240, 135);
        var source = PixelRect.FromOriginAndSize(0, 0, 1920, 1080);

        for (var x = 0; x < destination.Width; x += 7)
        {
            for (var y = 0; y < destination.Height; y += 5)
            {
                var point = new PixelPoint(x, y);
                var roundTrip = PipGeometry.MapToDestination(PipGeometry.MapToSource(point, destination, source), source, destination);
                Assert.Equal(point, roundTrip);
            }
        }
    }
}
