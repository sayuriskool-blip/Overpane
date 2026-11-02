namespace Overpane.Core.Windows;

/// <summary>
/// Identifies a top-level window robustly. HWND values are recycled, so a handle alone is not enough. Pairing
/// it with the owning process id and that process's start time lets code tell whether a remembered handle still
/// refers to the same window (journal replay, ADR-0005).
/// </summary>
/// <param name="Handle">The HWND value.</param>
/// <param name="ProcessId">Owning process id.</param>
/// <param name="ProcessStartTime">Owning process creation time as a FILETIME (UTC, 100 ns ticks since 1601).</param>
public readonly record struct WindowIdentity(nint Handle, uint ProcessId, long ProcessStartTime)
{
    /// <summary>True when the identity has a handle and an owning process.</summary>
    public bool IsValid => Handle != 0 && ProcessId != 0;

    /// <summary>True when <paramref name="other"/> is the same window of the same process instance.</summary>
    public bool IsSameInstanceAs(WindowIdentity other) =>
        Handle == other.Handle && ProcessId == other.ProcessId && ProcessStartTime == other.ProcessStartTime;
}
