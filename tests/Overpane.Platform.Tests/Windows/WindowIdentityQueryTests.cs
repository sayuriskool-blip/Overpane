using Overpane.Core.Windows;
using Overpane.Platform.Windows;

namespace Overpane.Platform.Tests.Windows;

public sealed class WindowIdentityQueryTests
{
    [Fact]
    public void Identity_of_live_window_has_current_process_and_start_time()
    {
        using var window = new TestWindow();

        Assert.True(WindowIdentityQuery.TryGet(window.Handle, out var identity));
        Assert.Equal(window.Handle, identity.Handle);
        Assert.Equal((uint)Environment.ProcessId, identity.ProcessId);
        Assert.NotEqual(0, identity.ProcessStartTime);
        Assert.True(WindowIdentityQuery.IsStillSameWindow(identity));
    }

    [Fact]
    public void Destroyed_window_is_no_longer_the_same_window_ADR_0005()
    {
        WindowIdentity identity;
        using (var window = new TestWindow())
        {
            Assert.True(WindowIdentityQuery.TryGet(window.Handle, out identity));
        }

        Assert.False(WindowIdentityQuery.IsStillSameWindow(identity));
    }

    [Fact]
    public void Different_process_start_time_is_not_the_same_instance()
    {
        using var window = new TestWindow();
        Assert.True(WindowIdentityQuery.TryGet(window.Handle, out var identity));

        var recycled = identity with { ProcessStartTime = identity.ProcessStartTime - 1 };

        Assert.False(WindowIdentityQuery.IsStillSameWindow(recycled));
    }
}
