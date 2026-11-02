using Overpane.Core.Geometry;
using Overpane.Core.Windows;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Graphics.Dwm;
using Windows.Win32.System.Threading;
using Windows.Win32.UI.WindowsAndMessaging;

namespace Overpane.Platform.Windows;

/// <summary>
/// Reads a <see cref="WindowSnapshot"/> for an HWND. Every query is read-only and safe on other processes' windows,
/// including elevated and hung ones: <c>GetWindowText</c> does not send <c>WM_GETTEXT</c> across processes, and the
/// process image is read with <c>PROCESS_QUERY_LIMITED_INFORMATION</c>, which degrades to a null path when denied.
/// </summary>
public static class WindowInspector
{
    private const int MaxClassNameLength = 256;
    private const int MaxTitleLength = 1024;
    private static readonly uint OwnProcessId = (uint)Environment.ProcessId;

    /// <summary>Snapshots <paramref name="hwnd"/>; false if the window does not exist.</summary>
    public static bool TryInspect(nint hwnd, out WindowSnapshot snapshot)
    {
        snapshot = null!;
        var handle = (HWND)hwnd;
        if (hwnd == 0 || !PInvoke.IsWindow(handle))
        {
            return false;
        }

        uint processId;
        unsafe
        {
            processId = 0;
            _ = PInvoke.GetWindowThreadProcessId(handle, &processId);
        }

        var owner = PInvoke.GetWindow(handle, GET_WINDOW_CMD.GW_OWNER);
        snapshot = new WindowSnapshot
        {
            Handle = hwnd,
            ClassName = GetClassName(handle),
            Title = GetTitle(handle),
            ProcessId = processId,
            ProcessImagePath = processId == 0 ? null : TryGetProcessImagePath(processId),
            Style = unchecked((uint)PInvoke.GetWindowLong(handle, WINDOW_LONG_PTR_INDEX.GWL_STYLE)),
            ExStyle = unchecked((uint)PInvoke.GetWindowLong(handle, WINDOW_LONG_PTR_INDEX.GWL_EXSTYLE)),
            OwnerHandle = owner,
            IsOwnerVisible = owner != HWND.Null && PInvoke.IsWindowVisible(owner),
            IsVisible = PInvoke.IsWindowVisible(handle),
            IsCloaked = IsCloaked(handle),
            IsMinimized = PInvoke.IsIconic(handle),
            IsMaximized = PInvoke.IsZoomed(handle),
            IsRoot = IsRootWindow(hwnd),
            Bounds = GetVisibleBounds(handle),
            Dpi = PInvoke.GetDpiForWindow(handle),
            IsOwnProcess = processId == OwnProcessId,
        };
        return true;
    }

    /// <summary>True when <paramref name="hwnd"/> is a top-level window (its own root ancestor).</summary>
    public static bool IsRootWindow(nint hwnd) =>
        hwnd != 0 && PInvoke.GetAncestor((HWND)hwnd, GET_ANCESTOR_FLAGS.GA_ROOT) == (HWND)hwnd;

    /// <summary>DWM cloak state (<c>DWMWA_CLOAKED</c> non-zero).</summary>
    public static bool IsCloaked(nint hwnd) => IsCloaked((HWND)hwnd);

    /// <summary>
    /// Visible bounds in physical pixels: <c>DWMWA_EXTENDED_FRAME_BOUNDS</c>, which excludes the invisible resize
    /// borders that <c>GetWindowRect</c> includes on Windows 10/11; falls back to the window rect.
    /// </summary>
    public static PixelRect GetVisibleBounds(nint hwnd) => GetVisibleBounds((HWND)hwnd);

    /// <summary>Full image path of a process, or null if it cannot be queried (exited, protected, access denied).</summary>
    public static string? TryGetProcessImagePath(uint processId)
    {
        using var process = PInvoke.OpenProcess_SafeHandle(PROCESS_ACCESS_RIGHTS.PROCESS_QUERY_LIMITED_INFORMATION, false, processId);
        if (process.IsInvalid)
        {
            return null;
        }

        Span<char> buffer = stackalloc char[1024];
        var length = (uint)buffer.Length;
        return PInvoke.QueryFullProcessImageName(process, PROCESS_NAME_FORMAT.PROCESS_NAME_WIN32, buffer, ref length)
            ? new string(buffer[..(int)length])
            : null;
    }

    private static string GetClassName(HWND handle)
    {
        Span<char> buffer = stackalloc char[MaxClassNameLength];
        var length = PInvoke.GetClassName(handle, buffer);
        return length > 0 ? new string(buffer[..length]) : string.Empty;
    }

    private static string GetTitle(HWND handle)
    {
        var length = PInvoke.GetWindowTextLength(handle);
        if (length <= 0)
        {
            return string.Empty;
        }

        Span<char> buffer = stackalloc char[Math.Min(length, MaxTitleLength) + 1];
        var copied = PInvoke.GetWindowText(handle, buffer);
        return copied > 0 ? new string(buffer[..copied]) : string.Empty;
    }

    private static unsafe bool IsCloaked(HWND handle)
    {
        uint cloaked = 0;
        return PInvoke.DwmGetWindowAttribute(handle, DWMWINDOWATTRIBUTE.DWMWA_CLOAKED, &cloaked, sizeof(uint)).Succeeded
            && cloaked != 0;
    }

    private static unsafe PixelRect GetVisibleBounds(HWND handle)
    {
        RECT rect;
        if (!PInvoke.DwmGetWindowAttribute(handle, DWMWINDOWATTRIBUTE.DWMWA_EXTENDED_FRAME_BOUNDS, &rect, (uint)sizeof(RECT)).Succeeded
            && !PInvoke.GetWindowRect(handle, out rect))
        {
            return default;
        }

        return new PixelRect(rect.left, rect.top, rect.right, rect.bottom);
    }
}
