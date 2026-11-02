# 03 — PiP (Picture in Picture) & Crop

Ref: research §3. PiP replaces a target with a small, always-on-top, live, optionally interactive view of it, or of a cropped region of it.

## 1. PiP lifecycle

| ID | Pri | Requirement |
|---|---|---|
| PIP-001 | P0 | Toggle PiP for the foreground window with hotkey **Alt+Q**, the toolbar **PIP** button, or by crop-from-native (CROP-001). Toggling again on the PiP view, or on its target, exits PiP. |
| PIP-002 | P0 | On enter, create a **PiP view**: borderless, topmost, `WS_EX_TOOLWINDOW|WS_EX_NOACTIVATE`. Register a **DWM thumbnail** of the target into it (`DwmRegisterThumbnail`), with `rcSource` = source region and `rcDestination` = PiP client area minus the title bar. |
| PIP-003 | P0 | Initial size: width = `DefaultPipSize% × 320 DIP` (setting **Default PiP size**, 25–400%, default 100%), height from the source aspect ratio. Initial position: bottom-right of the target's monitor work area, 24 DIP margin, avoiding other PiP views (cascade). |
| PIP-004 | P0 | **Hide original window** is the default. Setting **Show original window** (default **off**) can be toggled per PiP from PIP ▾ and the context menu. See §3. |
| PIP-005 | P0 | On exit, unregister the thumbnail and restore the target exactly: position, size, show state, alpha/layered state, taskbar tab, z-order, and activation. Then destroy the PiP view. When the original was hidden, activate it. |
| PIP-006 | P0 | If the target is destroyed, close its PiP view and clear its journal entry. |
| PIP-007 | P0 | **Multiple** PiP views can exist at once. Each is independent. |
| PIP-008 | P0 | Every target state change is journaled (SHELL-080) **before** it is applied. |

## 2. PiP view appearance & manipulation

| ID | Pri | Requirement |
|---|---|---|
| PIP-010 | P0 | 1 DIP border, black at 50% opacity. Drop shadow on Windows 11 (DWM). |
| PIP-011 | P0 | **Title bar** (setting **Show title bar**, default **on**), 24 DIP tall above the thumbnail: target icon, live target title (tracks `EVENT_OBJECT_NAMECHANGE`), and **Minimize** and **Close** buttons. Close exits PiP (PIP-005). Minimize does PIP-070. Right-click opens the context menu (PIP-030). Dragging it moves the view. |
| PIP-012 | P0 | **Move** by dragging the title bar, or by dragging the thumbnail when Interact is off (or per smart drag, PIP-043). Snaps to work-area edges within 10 DIP. Stays fully within the virtual screen. |
| PIP-013 | P0 | **Resize** from the edges and corners (8 DIP hit zones). With **Keep scale ratio** (per view, default **on**) the aspect ratio of the source region is preserved. Minimum 80×45 DIP. Maximum: the monitor work area. |
| PIP-014 | P0 | The thumbnail is letterboxed when Keep scale ratio is off. The source content is never distorted. |
| PIP-015 | P0 | Correct across monitors with different DPI (NFR-002). Dragging a view to another monitor rescales the chrome, not the thumbnail size in physical pixels. |
| PIP-016 | P0 | Not shown in Alt+Tab or on the taskbar while visible (it is a tool window). |
| PIP-017 | P1 | Mouse wheel over the title bar adjusts PiP opacity in 10% steps (40–100%). *Our convenience; P2 if contested.* |

## 3. Hidden original

| ID | Pri | Requirement |
|---|---|---|
| PIP-020 | P0 | When the original is hidden, the target must (a) be invisible to the user, (b) keep rendering so the thumbnail stays **live**, including video in Chromium and Gecko (ref #146, #479), (c) not appear on the taskbar or in Alt+Tab, and (d) not intercept input meant for other windows. The mechanism is chosen by SPIKE-01 (`docs/research/spikes.md`). |
| PIP-021 | P0 | If the hidden target minimizes itself, the live preview must keep working. Restore it silently, keeping it hidden (ref #242). |
| PIP-022 | P0 | With **Show original window** on, the target stays visible and untouched. Clicking the PiP (Interact off) **activates the original** instead of exiting PiP (ref #243). |
| PIP-023 | P1 | Turning Show original window on or off for a live PiP applies immediately and transitions correctly. |

## 4. Context menu

| ID | Pri | Requirement |
|---|---|---|
| PIP-030 | P0 | Right-click on the PiP (Interact off), or anywhere on the title bar, opens: **Exit PiP**; **Close window** (sends `WM_CLOSE` to the target); **Minimize PiP to taskbar**; **Minimize other windows to taskbar**; separator; **Live preview** ✓; **Keep scale ratio** ✓; **Show original window** ✓; **Show title bar** ✓; separator; **Crop region…**; **Remove crop** (when cropped); **Always on Top** ✓ (applies to the target after exit, AOT-033); **Interact** ✓. |

## 5. Click, hover preview, live preview

| ID | Pri | Requirement |
|---|---|---|
| PIP-035 | P0 | Left-click (no drag) on the thumbnail with Interact off: if the original is hidden, **exit PiP** and activate the target; otherwise activate the target (PIP-022). |
| PIP-036 | P0 | **Hover preview** (setting, default **on**): with Interact off, hovering the PiP for 300 ms shows a larger read-only live preview popup. It is placed beside the PiP on the side with the most space, sized to min(source region × 1.0, 50% of the work area). It disappears on mouse leave. It never covers the PiP itself. |
| PIP-037 | P0 | **Live preview** (per view, default **on**). When off, the view shows a static snapshot taken at the moment PiP was entered, and the hidden target may be minimized to save resources. Toggling back on resumes the live thumbnail. |

## 6. Interact mode

| ID | Pri | Requirement |
|---|---|---|
| PIP-040 | P0 | Toggle **Interact** with hotkey **Alt+1** (acts on the foreground PiP view, or the PiP under the cursor), the toolbar INTERACT button, or the context menu. It is auto-enabled on entering PiP when the target's process is in the **Interact apps list** (setting). Default list: chrome, msedge, brave, vivaldi, epic, slimbrowser, dragon, avastbrowser, firefox, winword, excel, onenote, powerpnt, outlook, slack, spotify, vlc, potplayer/potplayermini64, notepad++. |
| PIP-041 | P0 | While interacting, mouse input on the thumbnail is delivered to the **corresponding point** of the source region. This covers move, hover, buttons, double-click, wheel and horizontal wheel, and drag. Keyboard input goes to the target while the PiP view is "focused" for interaction. Targets must see real hover/leave semantics, must not lose focus on click, and wheel must not become arrow keys (ref v5.6). Mechanism: SPIKE-02. |
| PIP-042 | P0 | **Cursor mirroring:** the target's current cursor shape at the mapped point is shown on the thumbnail (ref #104). |
| PIP-043 | P0 | **Smart drag** (setting, default **on**). When a drag starts over non-text content, the drag moves the PiP view. Over text (I-beam cursor or a UIA text pattern at that point), the drag is routed to the target as a selection. With smart drag off, the view can be moved only by its title bar. |
| PIP-044 | P0 | **Read mode** (setting, default **on**). While interacting, show a magnified live preview around the mapped cursor point, including the cursor. Use 1:1 source pixels in a 480×300 DIP popup that follows the cursor and is placed so it does not cover the PiP area under the cursor. |
| PIP-045 | P1 | While interacting with a cropped PiP, outline the **crop region on the target** (a thin dashed overlay) whenever the original is visible (ref 5.20). |
| PIP-046 | P0 | Interact must not freeze the UI. All cross-process calls are non-blocking or timeboxed (`SendMessageTimeout`, ≤ 100 ms). |
| PIP-047 | P1 | Works for elevated targets via the helper (SHELL-061). |

## 7. Auto-move ("stay away from text or images")

| ID | Pri | Requirement |
|---|---|---|
| PIP-050 | P1 | Setting **Auto-move** (default **off**). Periodically (≤ 2 Hz while the screen content changes), and on the foreground window changing, the PiP view moves to the nearest position in its monitor work area where the content **beneath** it contains no text and no images. Policy: **Minimum movement**. |
| PIP-051 | P1 | Detection is **capture-based**: a Windows.Graphics.Capture monitor capture, with Overpane's own windows excluded via `WDA_EXCLUDEFROMCAPTURE`, a downscaled busy-region map, and an occupancy grid. Fallback: **UI Automation** element bounds of text and image controls. Settings show which detector is active. |
| PIP-052 | P1 | No oscillation: hysteresis (move only if the new spot is ≥ 32 DIP away and the current spot is "busy" for ≥ 500 ms), animated moves of 150 ms, and auto-move suspended while the user drags or hovers the view, plus 3 s after. |

## 8. Minimize to taskbar

| ID | Pri | Requirement |
|---|---|---|
| PIP-070 | P0 | **Minimize PiP to taskbar** (title bar button, context menu, hotkey for the active PiP): hide the PiP view and show a **taskbar button** for it. It must not show in Alt+Tab, except that the taskbar entry is acceptable. |
| PIP-071 | P0 | The taskbar button icon is the **target's app icon with a PiP or Crop badge overlay** (a composited icon, not `SetOverlayIcon`, so grouping works; ref 5.31.2). Its title is the target title. When taskbar grouping is on, it groups with the target app if possible (`System.AppUserModel.ID` of the target). |
| PIP-072 | P0 | Hovering the taskbar button shows a **live thumbnail** of the source. Aero Peek shows it too. When cropped, the crop region is **highlighted** in the thumbnail (dim outside). It must be correct on secondary monitors with a different DPI (ref 5.31.2). |
| PIP-073 | P0 | Clicking the taskbar button restores the PiP view at its previous position and size. Changing crop while minimized updates the badge. |
| PIP-074 | P0 | Tray **Minimize all PiPs** plus hotkey: every PiP view is minimized to the taskbar, keeping the sessions. *(Reference wording is ambiguous; ours: minimize the PiP views.)* |
| PIP-075 | P0 | Tray **Minimize & close all PiPs**: exit PiP for every view, then minimize each restored target. |

## 9. Crop

| ID | Pri | Requirement |
|---|---|---|
| CROP-001 | P0 | **Crop from native window**: toolbar **CROP** button (hidden by default; shown via Toolbar settings or PIP ▾ → "Show Crop button") or the Crop hotkey. Opens the **crop selector** over the target. Applying it enters PiP with that source region (two-step flow, ref #313). |
| CROP-002 | P0 | **Crop from PiP**: context menu "Crop region…" or the hotkey "Choose crop region (PiP)". Opens the selector over the PiP's source, and applies it to the existing view. |
| CROP-003 | P0 | **Crop selector UI:** a full-window overlay over the target (or over a temporary 1:1 view of the hidden source). Outside the selection is dimmed to 50% black. The selection has a dashed animated outline and 8 resize handles. The hint "Drag to select an area" is shown until the first drag. Esc cancels; Enter applies. |
| CROP-004 | P0 | **Action bar** under the selection, flipped above it if there is no room: **✓ Apply**, **▭ Select without title bar** (sets the selection to the client area), **⌖ Detect regions** (toggle, CROP-010), **↺ Reset** (full window), **✕ Cancel**. Tooltips on all of them. |
| CROP-005 | P0 | The selection is stored in **source-window client-relative physical pixels** and normalized fractions. The region survives window move, and is rescaled proportionally on target resize. If the target resizes so the region falls outside, it is clamped. |
| CROP-006 | P0 | Minimum crop size: 16×16 px. The PiP view adopts the crop's aspect ratio, keeping its current width. |
| CROP-007 | P0 | **Crop visibility mode** (setting): **Hide original window** (default) or **Crop into an additional PiP view**. In the second mode the original stays visible and a new PiP view is created, so several crops of one window can coexist. |
| CROP-008 | P1 | **Edit crop from the native window**: when the original is visible, an "Edit crop" action shows the selector on the real window, pre-filled with the current region. The PiP updates live while dragging (ref 5.22). |
| CROP-009 | P0 | "Remove crop" restores the full-window source and the aspect ratio. |
| CROP-010 | P1 | **Detect regions** (ref 5.29, #324): show "Detecting regions…", then collect candidate rectangles from the UI Automation tree of the target (bounding rects of panes, documents, images, groups, custom controls, video surfaces), plus image-analysis edges for opaque surfaces (Chromium/Electron content) such as letterboxed video with or without black bars. Hovering highlights the smallest candidate under the cursor, the wheel cycles to its parent or child, and a click selects it. Manual dragging still works. Detection times out after 1.5 s with partial results and runs off the UI thread. |
| CROP-011 | P2 | Snap the manual selection edges to detected candidate edges within 6 px (hold Alt to disable). |

## Acceptance tests

1. Chrome playing YouTube: Alt+Q. A PiP appears bottom-right, live and playing. The original is invisible and not on the taskbar or in Alt+Tab. Audio continues. Exit PiP and the window is back exactly where it was.
2. Resize the PiP with Keep scale ratio on and off. Check title bar, minimize and close.
3. Interact (Alt+1) on Chrome: hover links, click, scroll, type in the search box, select text. Smart drag moves the view from a blank area. The cursor is mirrored. Read mode popup works.
4. Notepad (not in the Interact list): Interact is off. Hover shows the big preview. A click exits PiP.
5. Crop Chrome's video element via Detect regions. The PiP shows only the video. Minimize to taskbar: the badge is Crop, and hover highlights the region.
6. Crop into an additional view: two crops of one Spotify window coexist, and the original stays visible.
7. Kill Overpane while 3 PiPs are active. The watchdog restores all 3 originals.
8. Mixed DPI: move the PiP between monitors. Interact mapping stays exact (click a 1-px target).
9. Auto-move on: drag a text document under the PiP. It hops to a blank area and does not oscillate.
10. Elevated window: PiP and Interact work after UAC.
