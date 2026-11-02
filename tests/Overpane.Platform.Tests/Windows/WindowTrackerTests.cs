using System.Drawing;
using System.Windows.Forms;
using Overpane.Core.Windows;
using Overpane.Platform.Tests.Support;
using Overpane.Platform.Windows;

namespace Overpane.Platform.Tests.Windows;

/// <summary>
/// End-to-end tracker tests against windows owned by this test process. The tracker runs on its own pumping thread
/// with <c>skipOwnProcess: false</c> so it sees the test windows. Events are filtered by handle and by a mark taken
/// after the window's creation events settle (creating a window raises its own name/location events), so concurrent
/// tests and other desktop activity do not interfere.
/// </summary>
public sealed class WindowTrackerTests : IDisposable
{
    private readonly MessageLoopThread _loop = new("WindowTracker test loop");
    private readonly EventRecorder _recorder = new();
    private readonly WindowTracker _tracker;

    public WindowTrackerTests()
    {
        ShowWindowQuirk.EnsureConsumed();
        _tracker = _loop.Invoke(() =>
        {
            var tracker = new WindowTracker(skipOwnProcess: false);
            tracker.WindowEvent += _recorder.Record;
            tracker.Start();
            return tracker;
        });
    }

    public void Dispose()
    {
        _loop.Invoke(_tracker.Dispose);
        _loop.Dispose();
        _recorder.Dispose();
    }

    [Fact]
    public void Shown_and_hidden_are_reported_SHELL_003()
    {
        using var window = new TestWindow(show: false);
        var mark = _recorder.Settle(window.Handle);

        window.Invoke(f => f.Show());
        Assert.True(_recorder.WaitFor(window.Handle, TrackerEventKind.Shown, mark));

        window.Invoke(f => f.Hide());
        Assert.True(_recorder.WaitFor(window.Handle, TrackerEventKind.Hidden, mark));
    }

    [Fact]
    public void Location_changes_are_coalesced_SHELL_003()
    {
        using var window = new TestWindow();
        var mark = _recorder.Settle(window.Handle);

        const int moves = 30;
        window.Invoke(f =>
        {
            for (var i = 0; i < moves; i++)
            {
                f.Location = new Point(220 + (i * 4), 220 + i);
            }
        });

        Assert.True(_recorder.WaitFor(window.Handle, TrackerEventKind.LocationChanged, mark));
        _recorder.WaitForQuiet(window.Handle, TimeSpan.FromMilliseconds(200)); // trailing flushes, if any
        var delivered = _recorder.KindsSince(mark, window.Handle).Count(k => k == TrackerEventKind.LocationChanged);

        Assert.InRange(delivered, 1, 5);
    }

    [Fact]
    public void Minimize_and_restore_are_reported_SHELL_003()
    {
        using var window = new TestWindow();
        var mark = _recorder.Settle(window.Handle);

        window.Invoke(f => f.WindowState = FormWindowState.Minimized);
        Assert.True(_recorder.WaitFor(window.Handle, TrackerEventKind.Minimized, mark));

        window.Invoke(f => f.WindowState = FormWindowState.Normal);
        Assert.True(_recorder.WaitFor(window.Handle, TrackerEventKind.Restored, mark));
    }

    [Fact]
    public void Title_change_is_reported_SHELL_003()
    {
        using var window = new TestWindow("Before");
        var mark = _recorder.Settle(window.Handle);

        window.Invoke(f => f.Text = "After");

        Assert.True(_recorder.WaitFor(window.Handle, TrackerEventKind.TitleChanged, mark));
    }

    [Fact]
    public void Destroy_is_reported_for_an_observed_window_even_though_the_hwnd_is_already_gone_SHELL_003()
    {
        var window = new TestWindow(show: false);
        var handle = window.Handle;
        var mark = _recorder.Settle(handle);
        _loop.Invoke(() => _tracker.Observe(handle));

        window.Dispose();

        Assert.True(_recorder.WaitFor(handle, TrackerEventKind.Destroyed, mark));
    }

    [Fact]
    public void Destroy_is_reported_for_windows_seen_through_other_events()
    {
        var window = new TestWindow("Seen");
        var handle = window.Handle;
        var mark = _recorder.Settle(handle);
        window.Invoke(f => f.Text = "Seen again");
        Assert.True(_recorder.WaitFor(handle, TrackerEventKind.TitleChanged, mark));

        window.Dispose();

        Assert.True(_recorder.WaitFor(handle, TrackerEventKind.Destroyed, mark));
    }

    [Fact]
    public void Pending_location_is_delivered_before_a_later_event_for_the_same_window()
    {
        using var window = new TestWindow();
        var mark = _recorder.Settle(window.Handle);

        window.Invoke(f =>
        {
            f.Location = new Point(300, 260);
            f.Text = "Moved then renamed";
        });

        Assert.True(_recorder.WaitFor(window.Handle, TrackerEventKind.TitleChanged, mark));
        var kinds = _recorder.KindsSince(mark, window.Handle).ToList();
        var location = kinds.IndexOf(TrackerEventKind.LocationChanged);
        var title = kinds.IndexOf(TrackerEventKind.TitleChanged);
        Assert.InRange(location, 0, title - 1);
    }

    [Fact]
    public void Top_level_z_order_change_is_reported_globally()
    {
        using var window = new TestWindow();
        var mark = _recorder.Settle(window.Handle);

        window.Invoke(f => f.TopMost = true);
        window.Invoke(f => f.TopMost = false);

        Assert.True(_recorder.WaitFor(0, TrackerEventKind.ZOrderChanged, mark));
    }

    [Fact]
    public void Foreground_is_reported_and_tracked_SHELL_003()
    {
        // Two windows, so a real foreground change happens after the mark. Where no foreground lock applies (CI
        // runners), a new window is already foreground once it has settled, so activating it again would raise
        // nothing new.
        using var first = new TestWindow("Foreground first");
        using var second = new TestWindow("Foreground second");
        _recorder.Settle(first.Handle);
        _recorder.Settle(second.Handle);

        const string lockedOut = "Windows' foreground lock did not let the test process take the foreground.";
        Assert.SkipUnless(TryActivate(first), lockedOut);
        var mark = _recorder.Settle(first.Handle);
        Assert.SkipUnless(TryActivate(second), lockedOut);

        var observed = _recorder.WaitFor(second.Handle, TrackerEventKind.Foreground, mark);
        if (!observed)
        {
            // GetForegroundWindow confirmed both activations, so a desktop that delivers no EVENT_SYSTEM_FOREGROUND at all
            // (seen on GitHub-hosted runners) cannot exercise this test. Any foreground event proves delivery works, and
            // then a missing one for our window is a real failure.
            var diagnostics = ForegroundDiagnostics(first, second, mark);
            Assert.SkipWhen(
                !_recorder.Events.Any(e => e.Kind == TrackerEventKind.Foreground),
                $"This desktop delivered no EVENT_SYSTEM_FOREGROUND even though the test windows became foreground. {diagnostics}");
            Assert.Fail($"No Foreground event for the newly activated window. {diagnostics}");
        }

        Assert.Equal(second.Handle, _loop.Invoke(() => _tracker.CurrentForeground));
    }

    private string ForegroundDiagnostics(TestWindow first, TestWindow second, int mark) =>
        $"first=0x{first.Handle:X} [{string.Join(",", _recorder.KindsSince(0, first.Handle))}] " +
        $"second=0x{second.Handle:X} [{string.Join(",", _recorder.KindsSince(0, second.Handle))}] " +
        $"mark={mark} foregroundEvents={_recorder.Events.Count(e => e.Kind == TrackerEventKind.Foreground)} " +
        $"current=0x{NativeTestMethods.GetForegroundWindow():X} tracked=0x{_loop.Invoke(() => _tracker.CurrentForeground):X}";

    private static bool TryActivate(TestWindow window)
    {
        window.Invoke(f => f.Activate());
        return SpinWait.SpinUntil(() => NativeTestMethods.GetForegroundWindow() == window.Handle, TimeSpan.FromSeconds(2));
    }

    [Fact]
    public void A_throwing_subscriber_does_not_stop_event_delivery()
    {
        using var window = new TestWindow("Throwing subscriber");
        var mark = _recorder.Settle(window.Handle);
        var calls = 0;
        void Throwing(object? sender, WindowEventArgs e)
        {
            if (e.Handle == window.Handle && e.Kind == TrackerEventKind.TitleChanged)
            {
                Interlocked.Increment(ref calls);
                throw new InvalidOperationException("subscriber failure");
            }
        }

        _loop.Invoke(() => _tracker.WindowEvent += Throwing);
        try
        {
            window.Invoke(f => f.Text = "First");
            Assert.True(_recorder.WaitFor(window.Handle, TrackerEventKind.TitleChanged, mark));
            window.Invoke(f => f.Text = "Second");
            Assert.True(_recorder.WaitUntil(_ =>
                _recorder.KindsSince(mark, window.Handle).Count(k => k == TrackerEventKind.TitleChanged) >= 2));
            Assert.True(Volatile.Read(ref calls) >= 2);
        }
        finally
        {
            _loop.Invoke(() => _tracker.WindowEvent -= Throwing);
        }
    }

    [Fact]
    public void Own_process_windows_are_skipped_by_default()
    {
        using var loop = new MessageLoopThread("Skip-own-process loop");
        using var recorder = new EventRecorder();
        var tracker = loop.Invoke(() =>
        {
            var t = new WindowTracker();
            t.WindowEvent += recorder.Record;
            t.Start();
            return t;
        });

        try
        {
            using var window = new TestWindow("Skipped");
            var mark = _recorder.Settle(window.Handle);
            window.Invoke(f => f.Text = "Still skipped");

            // Positive control: the test tracker (not skipping) sees the change.
            Assert.True(_recorder.WaitFor(window.Handle, TrackerEventKind.TitleChanged, mark));
            Assert.False(recorder.WaitUntil(events => events.Any(e => e.Handle == window.Handle), TimeSpan.FromMilliseconds(300)));
        }
        finally
        {
            loop.Invoke(tracker.Dispose);
        }
    }

    [Fact]
    public void Tracker_must_be_used_on_its_own_thread()
    {
        Assert.Throws<InvalidOperationException>(() => _tracker.Observe(1));
        Assert.Throws<InvalidOperationException>(_tracker.Dispose);
    }
}
