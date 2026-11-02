using Overpane.Core.Windows;

namespace Overpane.Core.Tests.Windows;

public sealed class WinEventNormalizerTests
{
    private const nint Hwnd = 0x1234;

    [Theory]
    [InlineData(WinEventIds.SystemForeground, TrackerEventKind.Foreground)]
    [InlineData(WinEventIds.SystemMoveSizeStart, TrackerEventKind.MoveSizeStarted)]
    [InlineData(WinEventIds.SystemMoveSizeEnd, TrackerEventKind.MoveSizeEnded)]
    [InlineData(WinEventIds.SystemMinimizeStart, TrackerEventKind.Minimized)]
    [InlineData(WinEventIds.SystemMinimizeEnd, TrackerEventKind.Restored)]
    [InlineData(WinEventIds.ObjectDestroy, TrackerEventKind.Destroyed)]
    [InlineData(WinEventIds.ObjectShow, TrackerEventKind.Shown)]
    [InlineData(WinEventIds.ObjectHide, TrackerEventKind.Hidden)]
    [InlineData(WinEventIds.ObjectReorder, TrackerEventKind.ZOrderChanged)]
    [InlineData(WinEventIds.ObjectLocationChange, TrackerEventKind.LocationChanged)]
    [InlineData(WinEventIds.ObjectNameChange, TrackerEventKind.TitleChanged)]
    [InlineData(WinEventIds.ObjectCloaked, TrackerEventKind.Cloaked)]
    [InlineData(WinEventIds.ObjectUncloaked, TrackerEventKind.Uncloaked)]
    public void Window_object_events_map_to_kinds_SHELL_003(uint eventId, TrackerEventKind expected)
    {
        Assert.Equal(expected, WinEventNormalizer.Normalize(eventId, Hwnd, WinEventIds.ObjIdWindow, WinEventIds.ChildIdSelf));
    }

    [Theory]
    [InlineData(WinEventIds.ObjectLocationChange, -9)] // OBJID_CURSOR
    [InlineData(WinEventIds.ObjectLocationChange, -8)] // OBJID_CARET
    [InlineData(WinEventIds.ObjectNameChange, -4)] // OBJID_CLIENT
    [InlineData(WinEventIds.ObjectShow, -3)] // OBJID_TITLEBAR
    public void Non_window_objects_are_ignored(uint eventId, int objectId)
    {
        Assert.Null(WinEventNormalizer.Normalize(eventId, Hwnd, objectId, WinEventIds.ChildIdSelf));
    }

    [Fact]
    public void Child_elements_and_null_windows_are_ignored()
    {
        Assert.Null(WinEventNormalizer.Normalize(WinEventIds.ObjectNameChange, Hwnd, WinEventIds.ObjIdWindow, childId: 3));
        Assert.Null(WinEventNormalizer.Normalize(WinEventIds.SystemForeground, 0, WinEventIds.ObjIdWindow, WinEventIds.ChildIdSelf));
    }

    [Fact]
    public void Client_reorder_maps_to_z_order_change_for_the_caller_to_resolve()
    {
        // Top-level z-order changes arrive as EVENT_OBJECT_REORDER on the desktop window's client (see KNOWLEDGE.md).
        Assert.Equal(TrackerEventKind.ZOrderChanged,
            WinEventNormalizer.Normalize(WinEventIds.ObjectReorder, Hwnd, WinEventIds.ObjIdClient, WinEventIds.ChildIdSelf));
    }

    [Fact]
    public void Unhandled_event_ids_are_ignored()
    {
        Assert.Null(WinEventNormalizer.Normalize(0x8005 /* EVENT_OBJECT_FOCUS */, Hwnd, WinEventIds.ObjIdWindow, WinEventIds.ChildIdSelf));
    }

    [Fact]
    public void Hook_ranges_cover_every_handled_event_and_nothing_else_in_between()
    {
        uint[] handled =
        [
            WinEventIds.SystemForeground, WinEventIds.SystemMoveSizeStart, WinEventIds.SystemMoveSizeEnd,
            WinEventIds.SystemMinimizeStart, WinEventIds.SystemMinimizeEnd, WinEventIds.ObjectDestroy,
            WinEventIds.ObjectShow, WinEventIds.ObjectHide, WinEventIds.ObjectReorder,
            WinEventIds.ObjectLocationChange, WinEventIds.ObjectNameChange, WinEventIds.ObjectCloaked,
            WinEventIds.ObjectUncloaked,
        ];

        var covered = WinEventIds.HookRanges.SelectMany(r => Enumerable.Range((int)r.Min, (int)(r.Max - r.Min + 1))).Select(i => (uint)i);

        Assert.Equal(handled.Order(), covered.Order());
    }
}
