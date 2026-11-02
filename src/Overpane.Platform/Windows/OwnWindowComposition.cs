using Overpane.Core.Geometry;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Graphics.Dwm;
using Windows.Win32.Graphics.Gdi;
using Windows.Win32.UI.WindowsAndMessaging;

namespace Overpane.Platform.Windows;

/// <summary>
/// Composition and placement helpers for Overpane's <em>own</em> top-level windows. Foreign windows are changed only
/// through <see cref="IWindowMutator"/>.
/// </summary>
public static class OwnWindowComposition
{
    /// <summary>
    /// Makes DWM honor the alpha channel of the window's client area, so fully transparent pixels show what is behind
    /// the window while the window keeps normal (rectangular) hit-testing (CGG-001). It enables blur-behind with an
    /// empty region: nothing is blurred, but DWM composes the redirection surface with alpha. This works on Windows 10
    /// and 11; extending the frame with <c>DwmExtendFrameIntoClientArea</c> does not, because Windows 11 fills the
    /// extended frame with the accent color (KNOWLEDGE.md).
    /// </summary>
    /// <returns>False if DWM refused, in which case the window stays opaque.</returns>
    public static bool EnablePerPixelAlpha(nint hwnd)
    {
        var region = PInvoke.CreateRectRgn(0, 0, -1, -1);
        try
        {
            var blurBehind = new DWM_BLURBEHIND
            {
                dwFlags = PInvoke.DWM_BB_ENABLE | PInvoke.DWM_BB_BLURREGION,
                fEnable = true,
                hRgnBlur = region,
            };
            return PInvoke.DwmEnableBlurBehindWindow((HWND)hwnd, in blurBehind).Succeeded;
        }
        finally
        {
            // DWM keeps its own copy of the region.
            PInvoke.DeleteObject(region);
        }
    }

    /// <summary>
    /// Reads the window's restored bounds (physical pixels, workspace coordinates) and whether it is maximized, as
    /// <c>GetWindowPlacement</c> reports them. Works while the window is minimized or hidden (CGG-010).
    /// </summary>
    public static unsafe bool TryGetPlacement(nint hwnd, out PixelRect normalBounds, out bool maximized)
    {
        var wp = new WINDOWPLACEMENT { length = (uint)sizeof(WINDOWPLACEMENT) };
        if (!PInvoke.GetWindowPlacement((HWND)hwnd, ref wp))
        {
            normalBounds = default;
            maximized = false;
            return false;
        }

        var normal = wp.rcNormalPosition;
        normalBounds = new PixelRect(normal.left, normal.top, normal.right, normal.bottom);
        maximized = wp.showCmd == SHOW_WINDOW_CMD.SW_SHOWMAXIMIZED ||
            (wp.showCmd == SHOW_WINDOW_CMD.SW_SHOWMINIMIZED && wp.flags.HasFlag(WINDOWPLACEMENT_FLAGS.WPF_RESTORETOMAXIMIZED));
        return true;
    }

    /// <summary>
    /// The work area (screen coordinates, physical pixels) of the monitor the window is on, and that monitor's DPI scale
    /// as the window sees it (1.0 = 96 DPI).
    /// </summary>
    public static unsafe bool TryGetWorkArea(nint hwnd, out PixelRect workArea, out double scale)
    {
        var monitor = PInvoke.MonitorFromWindow((HWND)hwnd, MONITOR_FROM_FLAGS.MONITOR_DEFAULTTOPRIMARY);
        var info = new MONITORINFO { cbSize = (uint)sizeof(MONITORINFO) };
        if (monitor.IsNull || !PInvoke.GetMonitorInfo(monitor, ref info))
        {
            workArea = default;
            scale = 1.0;
            return false;
        }

        var work = info.rcWork;
        workArea = new PixelRect(work.left, work.top, work.right, work.bottom);
        var dpi = PInvoke.GetDpiForWindow((HWND)hwnd);
        scale = dpi == 0 ? 1.0 : dpi / 96.0;
        return true;
    }

    /// <summary>
    /// True when the mouse pointer is inside <paramref name="screenRect"/> (screen coordinates, physical pixels) and
    /// that spot shows <paramref name="hwnd"/> or one of its child windows, i.e. no other window covers it.
    /// </summary>
    public static bool IsCursorOver(nint hwnd, PixelRect screenRect)
    {
        if (!PInvoke.GetCursorPos(out var point) || !screenRect.Contains(new PixelPoint(point.X, point.Y)))
        {
            return false;
        }

        var under = PInvoke.WindowFromPoint(point);
        return !under.IsNull && PInvoke.GetAncestor(under, GET_ANCESTOR_FLAGS.GA_ROOT) == (HWND)hwnd;
    }

    /// <summary>The window's rectangle in screen coordinates, physical pixels (GetWindowRect).</summary>
    public static bool TryGetBounds(nint hwnd, out PixelRect bounds)
    {
        if (!PInvoke.GetWindowRect((HWND)hwnd, out var rect))
        {
            bounds = default;
            return false;
        }

        bounds = new PixelRect(rect.left, rect.top, rect.right, rect.bottom);
        return true;
    }

    /// <summary>Moves and sizes a window in screen coordinates without activating it or changing its z-order.</summary>
    public static bool TrySetBounds(nint hwnd, PixelRect bounds) =>
        PInvoke.SetWindowPos(
            (HWND)hwnd, default, bounds.Left, bounds.Top, bounds.Width, bounds.Height,
            SET_WINDOW_POS_FLAGS.SWP_NOZORDER | SET_WINDOW_POS_FLAGS.SWP_NOACTIVATE | SET_WINDOW_POS_FLAGS.SWP_NOOWNERZORDER);

    /// <summary>
    /// Sets the restored bounds of a window that is not shown yet, without showing it. Windows moves bounds that would
    /// be entirely off-screen (e.g. a monitor was removed) back onto a monitor (CGG-010).
    /// </summary>
    public static unsafe bool TrySetHiddenPlacement(nint hwnd, PixelRect normalBounds)
    {
        var wp = new WINDOWPLACEMENT
        {
            length = (uint)sizeof(WINDOWPLACEMENT),
            showCmd = SHOW_WINDOW_CMD.SW_HIDE,
            rcNormalPosition = new RECT
            {
                left = normalBounds.Left,
                top = normalBounds.Top,
                right = normalBounds.Right,
                bottom = normalBounds.Bottom,
            },
        };
        return PInvoke.SetWindowPlacement((HWND)hwnd, in wp);
    }
}
