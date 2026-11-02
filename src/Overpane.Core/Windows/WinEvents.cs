namespace Overpane.Core.Windows;

/// <summary>Normalized window events raised by the window tracker (SHELL-003).</summary>
public enum TrackerEventKind
{
    /// <summary>The window became the foreground window.</summary>
    Foreground,

    /// <summary>The window was shown.</summary>
    Shown,

    /// <summary>The window was hidden.</summary>
    Hidden,

    /// <summary>The window was destroyed.</summary>
    Destroyed,

    /// <summary>The window was minimized.</summary>
    Minimized,

    /// <summary>The window was restored from minimized.</summary>
    Restored,

    /// <summary>The user started an interactive move or resize.</summary>
    MoveSizeStarted,

    /// <summary>The user finished an interactive move or resize.</summary>
    MoveSizeEnded,

    /// <summary>Position or size changed (coalesced; also fires on maximize/restore).</summary>
    LocationChanged,

    /// <summary>The window title changed.</summary>
    TitleChanged,

    /// <summary>
    /// Z-order changed. With a window handle: that window's position in the stack changed (minimize/restore). With
    /// handle 0: the top-level stack changed somewhere; Windows does not say which window moved (see KNOWLEDGE.md).
    /// </summary>
    ZOrderChanged,

    /// <summary>DWM cloaked the window (virtual desktop switch, suspend, shell hide).</summary>
    Cloaked,

    /// <summary>DWM uncloaked the window.</summary>
    Uncloaked,
}

/// <summary>Win32 WinEvent constants the tracker subscribes to.</summary>
public static class WinEventIds
{
    public const uint SystemForeground = 0x0003;
    public const uint SystemMoveSizeStart = 0x000A;
    public const uint SystemMoveSizeEnd = 0x000B;
    public const uint SystemMinimizeStart = 0x0016;
    public const uint SystemMinimizeEnd = 0x0017;
    public const uint ObjectDestroy = 0x8001;
    public const uint ObjectShow = 0x8002;
    public const uint ObjectHide = 0x8003;
    public const uint ObjectReorder = 0x8004;
    public const uint ObjectLocationChange = 0x800B;
    public const uint ObjectNameChange = 0x800C;
    public const uint ObjectCloaked = 0x8017;
    public const uint ObjectUncloaked = 0x8018;

    /// <summary><c>OBJID_WINDOW</c>: the event is about the window itself.</summary>
    public const int ObjIdWindow = 0;

    /// <summary><c>OBJID_CLIENT</c>: for <see cref="ObjectReorder"/>, the children of the HWND were reordered.</summary>
    public const int ObjIdClient = -4;

    /// <summary><c>CHILDID_SELF</c>.</summary>
    public const int ChildIdSelf = 0;

    /// <summary>
    /// Minimal contiguous event ranges covering every event above. Each range becomes one <c>SetWinEventHook</c>, so
    /// the system never delivers unrelated events (focus, selection, value changes …) to us.
    /// </summary>
    public static IReadOnlyList<(uint Min, uint Max)> HookRanges { get; } =
    [
        (SystemForeground, SystemForeground),
        (SystemMoveSizeStart, SystemMoveSizeEnd),
        (SystemMinimizeStart, SystemMinimizeEnd),
        (ObjectDestroy, ObjectReorder),
        (ObjectLocationChange, ObjectNameChange),
        (ObjectCloaked, ObjectUncloaked),
    ];
}

/// <summary>Maps raw WinEvent callbacks to <see cref="TrackerEventKind"/> (SHELL-003). Pure.</summary>
public static class WinEventNormalizer
{
    /// <summary>
    /// Returns the event kind, or null when the event is not about a window object itself (caret, cursor, child
    /// accessible objects …) or is not one the tracker handles. Whether the HWND is top-level is checked separately.
    /// One exception to "the window itself": <see cref="WinEventIds.ObjectReorder"/> with <c>OBJID_CLIENT</c> means
    /// the HWND's <em>children</em> were reordered; for the desktop window that is how top-level z-order changes are
    /// reported, so it maps to <see cref="TrackerEventKind.ZOrderChanged"/> and the caller resolves the HWND.
    /// </summary>
    public static TrackerEventKind? Normalize(uint eventId, nint hwnd, int objectId, int childId)
    {
        if (hwnd == 0 || childId != WinEventIds.ChildIdSelf)
        {
            return null;
        }

        if (objectId == WinEventIds.ObjIdClient)
        {
            return eventId == WinEventIds.ObjectReorder ? TrackerEventKind.ZOrderChanged : null;
        }

        if (objectId != WinEventIds.ObjIdWindow)
        {
            return null;
        }

        return eventId switch
        {
            WinEventIds.SystemForeground => TrackerEventKind.Foreground,
            WinEventIds.SystemMoveSizeStart => TrackerEventKind.MoveSizeStarted,
            WinEventIds.SystemMoveSizeEnd => TrackerEventKind.MoveSizeEnded,
            WinEventIds.SystemMinimizeStart => TrackerEventKind.Minimized,
            WinEventIds.SystemMinimizeEnd => TrackerEventKind.Restored,
            WinEventIds.ObjectDestroy => TrackerEventKind.Destroyed,
            WinEventIds.ObjectShow => TrackerEventKind.Shown,
            WinEventIds.ObjectHide => TrackerEventKind.Hidden,
            WinEventIds.ObjectReorder => TrackerEventKind.ZOrderChanged,
            WinEventIds.ObjectLocationChange => TrackerEventKind.LocationChanged,
            WinEventIds.ObjectNameChange => TrackerEventKind.TitleChanged,
            WinEventIds.ObjectCloaked => TrackerEventKind.Cloaked,
            WinEventIds.ObjectUncloaked => TrackerEventKind.Uncloaked,
            _ => null,
        };
    }
}
