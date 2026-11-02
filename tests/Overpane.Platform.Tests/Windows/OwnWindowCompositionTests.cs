using System.Drawing;
using Overpane.Core.Geometry;
using Overpane.Platform.Tests.Support;
using Overpane.Platform.Windows;

namespace Overpane.Platform.Tests.Windows;

public sealed class OwnWindowCompositionTests
{
    public OwnWindowCompositionTests() => ShowWindowQuirk.EnsureConsumed();

    [Fact]
    public void Per_pixel_alpha_can_be_enabled_on_an_own_window_CGG_001()
    {
        using var window = new TestWindow("Per-pixel alpha test");

        Assert.True(OwnWindowComposition.EnablePerPixelAlpha(window.Handle));
    }

    [Fact]
    public void Placement_of_a_hidden_window_round_trips_without_showing_it_CGG_010()
    {
        using var window = new TestWindow("Hidden placement test", new Rectangle(100, 100, 400, 300), show: false);
        var bounds = PixelRect.FromOriginAndSize(150, 160, 700, 500);

        Assert.True(OwnWindowComposition.TrySetHiddenPlacement(window.Handle, bounds));
        Assert.True(OwnWindowComposition.TryGetPlacement(window.Handle, out var read, out var maximized));

        Assert.Equal(bounds, read);
        Assert.False(maximized);
        Assert.False(window.Invoke(form => form.Visible));
    }

    [Fact]
    public void Placement_reports_a_maximized_window_CGG_010()
    {
        using var window = new TestWindow("Maximized placement test", new Rectangle(120, 120, 500, 400));
        Assert.True(OwnWindowComposition.TryGetPlacement(window.Handle, out var restored, out var wasMaximized));
        Assert.False(wasMaximized);

        window.Invoke(form => { form.WindowState = System.Windows.Forms.FormWindowState.Maximized; });

        Assert.True(OwnWindowComposition.TryGetPlacement(window.Handle, out var afterMaximize, out var maximized));
        Assert.True(maximized);
        Assert.Equal(restored, afterMaximize); // the restored bounds, not the maximized ones
    }

    [Fact]
    public void Work_area_and_scale_come_from_the_windows_monitor_CGG_010()
    {
        using var window = new TestWindow("Work area test");

        Assert.True(OwnWindowComposition.TryGetWorkArea(window.Handle, out var workArea, out var scale));

        Assert.False(workArea.IsEmpty);
        Assert.True(scale >= 1.0);
    }

    [Fact]
    public void Bounds_can_be_set_in_screen_coordinates_CGG_010()
    {
        using var window = new TestWindow("Set bounds test", new Rectangle(100, 100, 400, 300));
        var bounds = PixelRect.FromOriginAndSize(180, 190, 640, 480);

        Assert.True(OwnWindowComposition.TrySetBounds(window.Handle, bounds));

        var actual = window.Invoke(form => form.Bounds);
        Assert.Equal(new Rectangle(180, 190, 640, 480), actual);
    }
}
