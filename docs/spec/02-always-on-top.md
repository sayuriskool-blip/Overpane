# 02 — Always on Top (AOT)

Ref: research §2. Keeps a target above all non-topmost windows even when other windows are activated, and marks it with a configurable highlight border.

## Activation

| ID | Pri | Requirement |
|---|---|---|
| AOT-001 | P0 | Toggle AOT on the foreground window with hotkey **Alt+Z** (SHELL-031), the toolbar **TOP** button, or the PiP context menu. |
| AOT-002 | P0 | **Enable** = `SetWindowPos(hwnd, HWND_TOPMOST, …, SWP_NOMOVE|SWP_NOSIZE|SWP_NOACTIVATE|SWP_NOOWNERZORDER)`. **Disable** = the same call with `HWND_NOTOPMOST`. The window must not be activated, moved or resized. |
| AOT-003 | P0 | Overpane tracks the AOT windows **it set**. Windows that were already topmost before Overpane touched them are reported as on, but disabling them asks the user to confirm ("This window makes itself topmost; turning it off may not stick"). |
| AOT-004 | P0 | Hotkey **Disable Always on Top for all windows** (unbound by default) and a tray menu item: disable AOT on every window Overpane set. |
| AOT-005 | P1 | Optional toast "Always on Top: On/Off – <title>" when toggled by hotkey. Setting SHELL-033, default **off**. |

## Highlight border

| ID | Pri | Requirement |
|---|---|---|
| AOT-010 | P0 | Setting **Show border** (default **on**). Draw a frame **around the outside** of each AOT window's visible bounds (`DWMWA_EXTENDED_FRAME_BOUNDS`, not `GetWindowRect`, so invisible resize borders are excluded). |
| AOT-011 | P0 | Settings **Border color** (default `#E81123`), **Border width** (1–20 DIP, default 3), **Border opacity** (10–100%, default 100%). Changes apply live to all borders. |
| AOT-012 | P0 | On Windows 11, when the target has rounded corners (`DWMWA_WINDOW_CORNER_PREFERENCE` is not DONOTROUND and the window is not maximized), the border has matching rounded corners (8 DIP radius; 4 DIP for small-round). |
| AOT-013 | P0 | The border is a click-through (`WS_EX_TRANSPARENT|WS_EX_LAYERED|WS_EX_NOACTIVATE|WS_EX_TOOLWINDOW`), non-activating overlay. It is excluded from Alt+Tab and the taskbar, and kept **directly above** its target in z-order. It must never cover another topmost window that sits above the target. |
| AOT-014 | P0 | The border tracks **move and resize** in both axes with no visible lag (NFR-004). It handles DPI change when the target moves across monitors. |
| AOT-015 | P0 | The border is hidden while the target is **minimized** and comes back when the target is **restored** (ref 5.31.6). It is hidden while the target is **cloaked** (other virtual desktop, Task View), so it does not appear in other desktops' previews. It is hidden when the target is **maximized** and AOT is temporarily suspended (AOT-020). |
| AOT-016 | P0 | The border is removed immediately when the target is **destroyed** or AOT is disabled. No orphan borders (ref #43). |
| AOT-017 | P1 | The border stays **beneath** OS drag-and-drop feedback and is not drawn above windows that are higher in the topmost band. |
| AOT-018 | P1 | When Glass is active on the same target, the border is drawn **above** the glass overlay (ref 5.19 note). |
| AOT-019 | P2 | A maximized AOT window with no other window above it draws the border inside its monitor work area (inset) so it stays visible. |

## Disable when maximized

| ID | Pri | Requirement |
|---|---|---|
| AOT-020 | P0 | Per-window option **Disable when maximized**, in the TOP button's ▾ menu. While the target is maximized, topmost is temporarily removed and the border hidden. On restore from maximized, topmost and border are reapplied. The window remains logically "AOT on" throughout. |
| AOT-021 | P0 | Setting **Disable when maximized by default** (default **off**). It sets the initial per-window value when AOT is enabled. |

## Robustness

| ID | Pri | Requirement |
|---|---|---|
| AOT-030 | P0 | **Watchdog:** at most every 2 s, and also on `EVENT_SYSTEM_FOREGROUND`, verify that each logically-AOT window (not suspended by AOT-020) still has `WS_EX_TOPMOST`. If it has been dropped, re-apply it and log the event (ref v3.3.9, Edge). |
| AOT-031 | P0 | Elevated targets go through the elevation flow (SHELL-060…064). The border for an elevated target is drawn by the normal process; it only needs read access. |
| AOT-032 | P0 | Journal every topmost change (SHELL-080). Exiting the app (SHELL-041) and watchdog recovery (SHELL-081) remove topmost from every window Overpane set. |
| AOT-033 | P1 | Enabling AOT on a window that is in PiP applies to the **PiP view's target state**: the PiP view is always topmost, and AOT is remembered for when the window exits PiP. |
| AOT-034 | P1 | Owned windows (dialogs) of an AOT window are kept above their owner. Use `SWP_NOOWNERZORDER` correctly and do not break dialog z-order. |

## Acceptance tests (manual matrix; automate where feasible)

1. Notepad: Alt+Z, then click another window. Notepad stays on top. The border is visible and red, 3 px. Alt+Z again removes both.
2. Drag and resize the AOT window quickly. The border sticks with no trailing.
3. Minimize, then restore. The border disappears, then reappears.
4. Switch virtual desktop. No border on the other desktop, and none in Task View thumbnails of other desktops.
5. With *Disable when maximized* on: maximize, then a click on another window covers it. Restore, and it is topmost again.
6. Kill Overpane from Task Manager. The watchdog removes topmost from Notepad within 2 s.
7. Mixed DPI (100% + 150%): drag a window across monitors. The border stays pixel-aligned.
8. Windows 11 rounded window: the border corners match. Windows 10: square corners.
9. Elevated `regedit`: the toolbar shows the shield, a UAC prompt appears, and AOT works after consent.
