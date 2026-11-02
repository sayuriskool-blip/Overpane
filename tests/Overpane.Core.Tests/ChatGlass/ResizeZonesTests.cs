using Overpane.Core.ChatGlass;

namespace Overpane.Core.Tests.ChatGlass;

public sealed class ResizeZonesTests
{
    // A 840x1170 window at 150%: 21 px edge band, 42 px corner reach.
    private const int W = 840;
    private const int H = 1170;
    private const int Edge = 21;
    private const int Corner = 42;

    private static ResizeZone At(int x, int y) => ResizeZones.Classify(x, y, W, H, Edge, Corner);

    [Fact]
    public void Defaults_match_CGG_027()
    {
        Assert.Equal(14, ResizeZones.EdgeDip);
        Assert.Equal(28, ResizeZones.CornerDip);
    }

    [Theory]
    [InlineData(0, 500, ResizeZone.Left)]
    [InlineData(20, 500, ResizeZone.Left)]
    [InlineData(839, 500, ResizeZone.Right)]
    [InlineData(819, 500, ResizeZone.Right)]
    [InlineData(400, 0, ResizeZone.Top)]
    [InlineData(400, 20, ResizeZone.Top)]
    [InlineData(400, 1169, ResizeZone.Bottom)]
    [InlineData(400, 1149, ResizeZone.Bottom)]
    public void Edges_are_a_band_about_14_dip_deep_CGG_027(int x, int y, ResizeZone expected) =>
        Assert.Equal(expected, At(x, y));

    [Theory]
    [InlineData(21, 500)]
    [InlineData(818, 500)]
    [InlineData(400, 21)]
    [InlineData(400, 1148)]
    [InlineData(400, 600)]
    public void Just_inside_the_band_is_not_a_handle_CGG_027(int x, int y) =>
        Assert.Equal(ResizeZone.None, At(x, y));

    [Theory]
    [InlineData(0, 0, ResizeZone.TopLeft)]
    [InlineData(41, 5, ResizeZone.TopLeft)]      // along the top, past the band depth
    [InlineData(5, 41, ResizeZone.TopLeft)]      // along the left
    [InlineData(839, 0, ResizeZone.TopRight)]
    [InlineData(798, 5, ResizeZone.TopRight)]
    [InlineData(834, 41, ResizeZone.TopRight)]
    [InlineData(0, 1169, ResizeZone.BottomLeft)]
    [InlineData(41, 1165, ResizeZone.BottomLeft)]
    [InlineData(5, 1128, ResizeZone.BottomLeft)]
    [InlineData(839, 1169, ResizeZone.BottomRight)]
    [InlineData(798, 1165, ResizeZone.BottomRight)]
    [InlineData(834, 1128, ResizeZone.BottomRight)]
    public void Corners_reach_further_along_both_edges_CGG_027(int x, int y, ResizeZone expected) =>
        Assert.Equal(expected, At(x, y));

    [Theory]
    [InlineData(42, 5, ResizeZone.Top)]
    [InlineData(5, 42, ResizeZone.Left)]
    [InlineData(797, 5, ResizeZone.Top)]
    [InlineData(834, 1127, ResizeZone.Right)]
    public void Past_the_corner_reach_is_a_plain_edge(int x, int y, ResizeZone expected) =>
        Assert.Equal(expected, At(x, y));

    [Fact]
    public void Corner_interior_beyond_the_band_is_not_a_handle()
    {
        // Inside the corner square but deeper than the band on both axes: page or caption.
        Assert.Equal(ResizeZone.None, At(30, 30));
    }

    [Theory]
    [InlineData(-1, 10)]
    [InlineData(10, -1)]
    [InlineData(840, 10)]
    [InlineData(10, 1170)]
    public void Points_outside_the_window_are_none(int x, int y) =>
        Assert.Equal(ResizeZone.None, At(x, y));

    [Fact]
    public void Tiny_window_keeps_a_middle_that_is_not_a_handle()
    {
        Assert.Equal(ResizeZone.None, ResizeZones.Classify(30, 30, 60, 60, 21, 42));
        Assert.Equal(ResizeZone.TopLeft, ResizeZones.Classify(0, 0, 60, 60, 21, 42));
    }
}
