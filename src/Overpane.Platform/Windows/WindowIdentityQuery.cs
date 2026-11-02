using Overpane.Core.Windows;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.Threading;

namespace Overpane.Platform.Windows;

/// <summary>Builds <see cref="WindowIdentity"/> values for live windows.</summary>
public static class WindowIdentityQuery
{
    /// <summary>
    /// Gets the identity of <paramref name="hwnd"/>. Returns false if the window no longer exists or its process
    /// cannot be queried (the start time is then 0 and only <see cref="WindowIdentity.Handle"/> and
    /// <see cref="WindowIdentity.ProcessId"/> are meaningful).
    /// </summary>
    public static bool TryGet(nint hwnd, out WindowIdentity identity)
    {
        identity = default;
        var handle = (HWND)hwnd;
        if (!PInvoke.IsWindow(handle))
        {
            return false;
        }

        uint processId = 0;
        unsafe
        {
            _ = PInvoke.GetWindowThreadProcessId(handle, &processId);
        }

        if (processId == 0)
        {
            return false;
        }

        var startTime = TryGetProcessStartTime(processId, out var start) ? start : 0;
        identity = new WindowIdentity(hwnd, processId, startTime);
        return startTime != 0;
    }

    /// <summary>
    /// True when <paramref name="remembered"/> still refers to a live window of the same process instance.
    /// </summary>
    public static bool IsStillSameWindow(WindowIdentity remembered) =>
        TryGet(remembered.Handle, out var current) && current.IsSameInstanceAs(remembered);

    /// <summary>Creation time (FILETIME ticks) of a process, using the least-privileged access right.</summary>
    public static bool TryGetProcessStartTime(uint processId, out long startTime)
    {
        startTime = 0;
        using var process = PInvoke.OpenProcess_SafeHandle(PROCESS_ACCESS_RIGHTS.PROCESS_QUERY_LIMITED_INFORMATION, false, processId);
        if (process.IsInvalid)
        {
            return false;
        }

        if (!PInvoke.GetProcessTimes(process, out var creation, out _, out _, out _))
        {
            return false;
        }

        startTime = ((long)(uint)creation.dwHighDateTime << 32) | (uint)creation.dwLowDateTime;
        return startTime != 0;
    }
}
