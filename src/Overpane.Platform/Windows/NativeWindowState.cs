using System.Runtime.InteropServices;
using Overpane.Core.Geometry;
using Overpane.Core.Journal;
using Overpane.Core.Windows;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Graphics.Gdi;
using Windows.Win32.UI.Shell;
using Windows.Win32.UI.WindowsAndMessaging;

namespace Overpane.Platform.Windows;

/// <summary>
/// Low-level reads/writes of foreign-window state, shared by <see cref="WindowMutator"/> and <see cref="JournalReplayer"/>.
/// Positioning uses <c>SWP_ASYNCWINDOWPOS</c> so a hung target can never block us; synchronous calls (style and
/// placement writes) are skipped for hung windows.
/// </summary>
internal static class NativeWindowState
{
    internal const uint ExTopmost = (uint)WINDOW_EX_STYLE.WS_EX_TOPMOST;
    internal const uint ExLayered = (uint)WINDOW_EX_STYLE.WS_EX_LAYERED;

    private const SET_WINDOW_POS_FLAGS ZOrderOnly =
        SET_WINDOW_POS_FLAGS.SWP_NOMOVE | SET_WINDOW_POS_FLAGS.SWP_NOSIZE | SET_WINDOW_POS_FLAGS.SWP_NOACTIVATE |
        SET_WINDOW_POS_FLAGS.SWP_NOOWNERZORDER | SET_WINDOW_POS_FLAGS.SWP_ASYNCWINDOWPOS;

    private const SET_WINDOW_POS_FLAGS FrameOnly =
        SET_WINDOW_POS_FLAGS.SWP_NOMOVE | SET_WINDOW_POS_FLAGS.SWP_NOSIZE | SET_WINDOW_POS_FLAGS.SWP_NOZORDER |
        SET_WINDOW_POS_FLAGS.SWP_NOACTIVATE | SET_WINDOW_POS_FLAGS.SWP_NOOWNERZORDER | SET_WINDOW_POS_FLAGS.SWP_FRAMECHANGED |
        SET_WINDOW_POS_FLAGS.SWP_ASYNCWINDOWPOS;

    private const SET_WINDOW_POS_FLAGS MoveSizeOnly =
        SET_WINDOW_POS_FLAGS.SWP_NOZORDER | SET_WINDOW_POS_FLAGS.SWP_NOACTIVATE | SET_WINDOW_POS_FLAGS.SWP_NOOWNERZORDER |
        SET_WINDOW_POS_FLAGS.SWP_ASYNCWINDOWPOS;

    public static bool IsHung(nint hwnd) => PInvoke.IsHungAppWindow((HWND)hwnd);

    public static bool TryReadExStyle(nint hwnd, out uint exStyle)
    {
        Marshal.SetLastPInvokeError(0);
        exStyle = unchecked((uint)PInvoke.GetWindowLong((HWND)hwnd, WINDOW_LONG_PTR_INDEX.GWL_EXSTYLE));
        return exStyle != 0 || Marshal.GetLastPInvokeError() == 0;
    }

    public static bool TryWriteExStyle(nint hwnd, uint exStyle, out int error)
    {
        Marshal.SetLastPInvokeError(0);
        var previous = PInvoke.SetWindowLong((HWND)hwnd, WINDOW_LONG_PTR_INDEX.GWL_EXSTYLE, unchecked((int)exStyle));
        error = previous == 0 ? Marshal.GetLastPInvokeError() : 0;
        return error == 0;
    }

    /// <summary>Applies the style change visually (some extended styles only take effect after a frame change).</summary>
    public static void NotifyFrameChanged(nint hwnd) =>
        PInvoke.SetWindowPos((HWND)hwnd, default, 0, 0, 0, 0, FrameOnly);

    public static bool TrySetTopmost(nint hwnd, bool topmost, out int error)
    {
        var insertAfter = topmost ? HWND.HWND_TOPMOST : HWND.HWND_NOTOPMOST;
        var ok = PInvoke.SetWindowPos((HWND)hwnd, insertAfter, 0, 0, 0, 0, ZOrderOnly);
        error = ok ? 0 : Marshal.GetLastPInvokeError();
        return ok;
    }

    public static bool TrySetBounds(nint hwnd, PixelRect bounds, out int error)
    {
        var ok = PInvoke.SetWindowPos((HWND)hwnd, default, bounds.Left, bounds.Top, bounds.Width, bounds.Height, MoveSizeOnly);
        error = ok ? 0 : Marshal.GetLastPInvokeError();
        return ok;
    }

    public static unsafe bool TryReadLayeredAttributes(nint hwnd, out uint colorKey, out byte alpha, out uint flags)
    {
        COLORREF key;
        byte a;
        LAYERED_WINDOW_ATTRIBUTES_FLAGS f;
        var ok = PInvoke.GetLayeredWindowAttributes((HWND)hwnd, &key, &a, &f);
        colorKey = key.Value;
        alpha = a;
        flags = (uint)f;
        return ok;
    }

    public static bool TrySetLayeredAttributes(nint hwnd, uint colorKey, byte alpha, uint flags, out int error)
    {
        var ok = PInvoke.SetLayeredWindowAttributes((HWND)hwnd, (COLORREF)colorKey, alpha, (LAYERED_WINDOW_ATTRIBUTES_FLAGS)flags);
        error = ok ? 0 : Marshal.GetLastPInvokeError();
        return ok;
    }

    public static unsafe void Redraw(nint hwnd) =>
        PInvoke.RedrawWindow(
            (HWND)hwnd, null, HRGN.Null,
            REDRAW_WINDOW_FLAGS.RDW_ERASE | REDRAW_WINDOW_FLAGS.RDW_INVALIDATE | REDRAW_WINDOW_FLAGS.RDW_FRAME | REDRAW_WINDOW_FLAGS.RDW_ALLCHILDREN);

    public static unsafe bool TryReadPlacement(nint hwnd, out PlacementOriginal placement)
    {
        var wp = new WINDOWPLACEMENT { length = (uint)sizeof(WINDOWPLACEMENT) };
        if (!PInvoke.GetWindowPlacement((HWND)hwnd, ref wp))
        {
            placement = null!;
            return false;
        }

        var normal = wp.rcNormalPosition;
        placement = new PlacementOriginal(
            (int)wp.showCmd,
            (uint)wp.flags,
            new PixelRect(normal.left, normal.top, normal.right, normal.bottom),
            new PixelPoint(wp.ptMinPosition.X, wp.ptMinPosition.Y),
            new PixelPoint(wp.ptMaxPosition.X, wp.ptMaxPosition.Y));
        return true;
    }

    public static unsafe bool TryWritePlacement(nint hwnd, PlacementOriginal placement, out int error)
    {
        var wp = new WINDOWPLACEMENT
        {
            length = (uint)sizeof(WINDOWPLACEMENT),
            flags = (WINDOWPLACEMENT_FLAGS)placement.Flags,
            showCmd = (SHOW_WINDOW_CMD)JournalRules.NonActivatingShowCommand(placement.ShowCommand),
            ptMinPosition = new System.Drawing.Point(placement.MinPosition.X, placement.MinPosition.Y),
            ptMaxPosition = new System.Drawing.Point(placement.MaxPosition.X, placement.MaxPosition.Y),
            rcNormalPosition = new RECT
            {
                left = placement.NormalBounds.Left,
                top = placement.NormalBounds.Top,
                right = placement.NormalBounds.Right,
                bottom = placement.NormalBounds.Bottom,
            },
        };
        var ok = PInvoke.SetWindowPlacement((HWND)hwnd, in wp);
        error = ok ? 0 : Marshal.GetLastPInvokeError();
        return ok;
    }

    public static bool TrySetTaskbarTab(nint hwnd, bool visible, out int error)
    {
        ITaskbarList? taskbar = null;
        try
        {
            taskbar = (ITaskbarList)new TaskbarList();
            taskbar.HrInit();
            if (visible)
            {
                taskbar.AddTab((HWND)hwnd);
            }
            else
            {
                taskbar.DeleteTab((HWND)hwnd);
            }

            error = 0;
            return true;
        }
        catch (COMException ex)
        {
            error = ex.HResult;
            return false;
        }
        finally
        {
            if (taskbar is not null)
            {
                Marshal.FinalReleaseComObject(taskbar);
            }
        }
    }

    /// <summary>
    /// True when the journaled target still exists and belongs to the same process instance. Entries recorded
    /// without a process start time (it could not be read) fall back to matching the owning process id.
    /// </summary>
    public static bool IsLive(WindowIdentity target)
    {
        if (target.ProcessStartTime != 0)
        {
            return WindowIdentityQuery.IsStillSameWindow(target);
        }

        WindowIdentityQuery.TryGet(target.Handle, out var current);
        return current.IsValid && current.ProcessId == target.ProcessId;
    }
}
