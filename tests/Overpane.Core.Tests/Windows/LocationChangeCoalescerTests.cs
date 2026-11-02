using Overpane.Core.Windows;

namespace Overpane.Core.Tests.Windows;

public sealed class LocationChangeCoalescerTests
{
    [Fact]
    public void First_add_requests_a_flush_and_later_adds_do_not()
    {
        var coalescer = new LocationChangeCoalescer();

        Assert.True(coalescer.Add(1));
        Assert.False(coalescer.Add(1));
        Assert.False(coalescer.Add(2));
        Assert.True(coalescer.HasPending);
    }

    [Fact]
    public void Drain_returns_each_window_once_in_first_changed_order_SHELL_003()
    {
        var coalescer = new LocationChangeCoalescer();
        foreach (var hwnd in new nint[] { 3, 1, 3, 2, 1, 3 })
        {
            coalescer.Add(hwnd);
        }

        Assert.Equal([3, 1, 2], coalescer.Drain());
        Assert.False(coalescer.HasPending);
        Assert.Empty(coalescer.Drain());
    }

    [Fact]
    public void Add_after_drain_requests_a_new_flush()
    {
        var coalescer = new LocationChangeCoalescer();
        coalescer.Add(1);
        coalescer.Drain();

        Assert.True(coalescer.Add(1));
    }

    [Fact]
    public void TryTake_removes_one_pending_window()
    {
        var coalescer = new LocationChangeCoalescer();
        coalescer.Add(1);
        coalescer.Add(2);

        Assert.True(coalescer.TryTake(1));
        Assert.False(coalescer.TryTake(1));
        Assert.False(coalescer.TryTake(99));
        Assert.Equal([2], coalescer.Drain());
    }

    [Fact]
    public void Taking_the_last_pending_window_clears_the_pending_state()
    {
        var coalescer = new LocationChangeCoalescer();
        coalescer.Add(7);

        Assert.True(coalescer.TryTake(7));
        Assert.False(coalescer.HasPending);
        Assert.True(coalescer.Add(8)); // next add requests a flush again
    }
}
