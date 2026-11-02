using Overpane.Core.Windows;
using Overpane.Platform.Windows;

namespace Overpane.Platform.Tests.Support;

/// <summary>Thread-safe recorder of tracker events with condition waits (no fixed sleeps).</summary>
internal sealed class EventRecorder : IDisposable
{
    private readonly Lock _gate = new();
    private readonly List<WindowEventArgs> _events = [];
    private readonly AutoResetEvent _changed = new(false);

    public void Record(object? sender, WindowEventArgs e)
    {
        lock (_gate)
        {
            _events.Add(e);
        }

        _changed.Set();
    }

    /// <summary>Snapshot of all events recorded so far.</summary>
    public IReadOnlyList<WindowEventArgs> Events
    {
        get
        {
            lock (_gate)
            {
                return [.. _events];
            }
        }
    }

    /// <summary>Events of <paramref name="kind"/> for <paramref name="handle"/>.</summary>
    public int Count(nint handle, TrackerEventKind kind) => Events.Count(e => e.Handle == handle && e.Kind == kind);

    /// <summary>Waits until <paramref name="condition"/> holds over the recorded events, or the timeout elapses.</summary>
    public bool WaitUntil(Func<IReadOnlyList<WindowEventArgs>, bool> condition, TimeSpan? timeout = null)
    {
        var deadline = DateTime.UtcNow + (timeout ?? TimeSpan.FromSeconds(5));
        while (true)
        {
            if (condition(Events))
            {
                return true;
            }

            var remaining = deadline - DateTime.UtcNow;
            if (remaining <= TimeSpan.Zero)
            {
                return false;
            }

            _changed.WaitOne(remaining);
        }
    }

    /// <summary>
    /// Waits until no event for <paramref name="handle"/> has arrived for <paramref name="quietPeriod"/>
    /// (or the timeout elapses). Use it to let a burst settle before counting.
    /// </summary>
    public void WaitForQuiet(nint handle, TimeSpan quietPeriod, TimeSpan? timeout = null)
    {
        var deadline = DateTime.UtcNow + (timeout ?? TimeSpan.FromSeconds(5));
        var lastCount = -1;
        var lastChange = DateTime.UtcNow;
        while (DateTime.UtcNow < deadline)
        {
            var count = Events.Count(e => e.Handle == handle);
            if (count != lastCount)
            {
                lastCount = count;
                lastChange = DateTime.UtcNow;
            }
            else if (DateTime.UtcNow - lastChange >= quietPeriod)
            {
                return;
            }

            _changed.WaitOne(quietPeriod / 4);
        }
    }

    /// <summary>Position to pass as <c>since</c> so later waits ignore everything recorded so far.</summary>
    public int Mark() => Events.Count;

    /// <summary>Events recorded after <paramref name="since"/> for <paramref name="handle"/>.</summary>
    public IReadOnlyList<TrackerEventKind> KindsSince(int since, nint handle) =>
        [.. Events.Skip(since).Where(e => e.Handle == handle).Select(e => e.Kind)];

    /// <summary>Waits for an event of <paramref name="kind"/> for <paramref name="handle"/> recorded after <paramref name="since"/>.</summary>
    public bool WaitFor(nint handle, TrackerEventKind kind, int since = 0, TimeSpan? timeout = null) =>
        WaitUntil(events => events.Skip(since).Any(e => e.Handle == handle && e.Kind == kind), timeout);

    /// <summary>Creates a window and waits for its creation events to settle, returning the mark after them.</summary>
    public int Settle(nint handle)
    {
        WaitForQuiet(handle, TimeSpan.FromMilliseconds(150));
        return Mark();
    }

    public void Dispose() => _changed.Dispose();
}
