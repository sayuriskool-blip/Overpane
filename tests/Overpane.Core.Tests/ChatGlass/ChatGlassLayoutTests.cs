using Overpane.Core.ChatGlass;
using Overpane.Core.Geometry;

namespace Overpane.Core.Tests.ChatGlass;

public sealed class ChatGlassLayoutTests
{
    [Fact]
    public void Default_size_scales_with_dpi_and_is_centered_CGG_010()
    {
        // The development PC's primary monitor: 3840x2160 at 150%, taskbar at the bottom.
        var workArea = new PixelRect(0, 0, 3840, 2088);

        var bounds = ChatGlassLayout.DefaultBounds(workArea, scale: 1.5);

        Assert.Equal(new PixelRect(1500, 459, 2340, 1629), bounds);
    }

    [Fact]
    public void Default_bounds_fit_a_small_work_area_on_any_monitor_CGG_010()
    {
        var workArea = PixelRect.FromOriginAndSize(-1366, 100, 1366, 728);

        var bounds = ChatGlassLayout.DefaultBounds(workArea, scale: 1.0);

        Assert.Equal(560, bounds.Width);
        Assert.Equal(655, bounds.Height); // 90% of 728
        Assert.Equal(bounds, workArea.Intersect(bounds));
        Assert.Equal(workArea.Left + ((workArea.Width - bounds.Width) / 2), bounds.Left);
        Assert.Equal(workArea.Top + ((workArea.Height - bounds.Height) / 2), bounds.Top);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-2.0)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void Invalid_scale_falls_back_to_100_percent(double scale)
    {
        var bounds = ChatGlassLayout.DefaultBounds(new PixelRect(0, 0, 1920, 1040), scale);

        Assert.Equal(ChatGlassLayout.DefaultWidthDip, bounds.Width);
        Assert.Equal(ChatGlassLayout.DefaultHeightDip, bounds.Height);
    }
}
