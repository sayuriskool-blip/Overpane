namespace Overpane.Core.Windows;

/// <summary>
/// Collapses bursts of location-change events into at most one per window per flush (SHELL-003). A drag produces a
/// location event per mouse move; consumers only need the latest position once per frame. Not thread-safe: the
/// tracker uses it on its hook thread only.
/// </summary>
public sealed class LocationChangeCoalescer
{
    private readonly List<nint> _order = [];
    private readonly HashSet<nint> _pending = [];

    /// <summary>True when at least one window has an unflushed location change.</summary>
    public bool HasPending => _pending.Count > 0;

    /// <summary>
    /// Records a location change. Returns true when this is the first pending change since the last
    /// <see cref="Drain"/>, so the caller should schedule a flush.
    /// </summary>
    public bool Add(nint hwnd)
    {
        var wasEmpty = _pending.Count == 0;
        if (_pending.Add(hwnd))
        {
            _order.Add(hwnd);
        }

        return wasEmpty;
    }

    /// <summary>
    /// Removes a pending change for <paramref name="hwnd"/>. Returns true if one was pending. Used to deliver a window's
    /// location before another event about the same window (ordering), or to drop it when the window is destroyed.
    /// </summary>
    public bool TryTake(nint hwnd)
    {
        if (!_pending.Remove(hwnd))
        {
            return false;
        }

        _order.Remove(hwnd);
        return true;
    }

    /// <summary>Returns all pending windows in first-changed order and clears them.</summary>
    public IReadOnlyList<nint> Drain()
    {
        if (_pending.Count == 0)
        {
            return [];
        }

        var drained = _order.ToArray();
        _order.Clear();
        _pending.Clear();
        return drained;
    }
}
