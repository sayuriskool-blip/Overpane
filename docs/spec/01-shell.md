# 01 — Shell: arrow & toolbar, tray, hotkeys, settings, elevation, safety

The shell is everything shared by the three features. Ref: research §1.

## Window eligibility

| ID | Pri | Requirement |
|---|---|---|
| SHELL-001 | P0 | A window is **eligible** for features and the arrow only if all of these hold:<br>• top-level (root, not `WS_CHILD`);<br>• visible and not cloaked;<br>• non-zero size unless minimized;<br>• not owned by Overpane;<br>• not a shell surface (class list in `EligibilityRules.ShellWindowClasses`);<br>• not a tool window (`WS_EX_TOOLWINDOW`) and not non-activating (`WS_EX_NOACTIVATE`), unless it has `WS_EX_APPWINDOW`;<br>• not owned by a **visible** window, unless it has `WS_EX_APPWINDOW` (windows owned by a hidden "application" window, the VB6/Delphi pattern, stay eligible);<br>• has a standard app frame: `WS_CAPTION`, a sizing border, a system menu, min/max boxes, `WS_EX_APPWINDOW`, or `ApplicationFrameWindow`. This keeps frameless Chromium/Electron apps eligible;<br>• not excluded by SHELL-050. |
| SHELL-002 | P0 | UWP/WinUI apps hosted in `ApplicationFrameWindow` are eligible. Features act on the frame window. |
| SHELL-003 | P0 | Window tracking is event-driven via `SetWinEventHook`: foreground, location change, minimize start/end, show/hide, destroy, cloak/uncloak, name change. Only cheap work runs on the hook thread. Everything else is marshalled to the owning feature. |

## Arrow (title-bar trigger)

| ID | Pri | Requirement |
|---|---|---|
| SHELL-010 | P0 | When an eligible window is foreground, draw a small **chevron tab** attached to the top edge of its title bar. Default position: **horizontal center** of the caption area, avoiding caption buttons. Ref §1.1. |
| SHELL-011 | P0 | The arrow follows the window as it moves and resizes, hides while the window is minimized, maximized-fullscreen (no caption), or not foreground, and never takes focus. |
| SHELL-012 | P1 | Setting **Arrow position**: Left, Center (default), or Right. |
| SHELL-013 | P1 | The arrow can be **dragged horizontally** along the caption. The offset is remembered as a fraction of caption width. Setting **Disable arrow drag** (default off) locks it. |
| SHELL-014 | P1 | Settings for **arrow color** (default: system accent) and **arrow thickness** (100%–400%, default 100%). |
| SHELL-015 | P1 | Alternative trigger, **Integrate with minimize button** (default off). Hovering the target's minimize button for the hover time shows the toolbar, and the arrow is hidden. If the window has no minimize button, fall back to the arrow. |
| SHELL-016 | P0 | Elevated targets show the arrow with a **shield** badge. See SHELL-060. |

## Toolbar

| ID | Pri | Requirement |
|---|---|---|
| SHELL-020 | P0 | Hovering the arrow for **Hover time** (setting; default **500 ms**; range 0–2000 ms) expands the toolbar below the arrow, clamped to the monitor work area. Moving the pointer away for 400 ms, or pressing Esc, collapses it. |
| SHELL-021 | P0 | Buttons in this order, each with an icon, an uppercase caption and a toggled state: **PIP** (shown by default), **CROP** (hidden), **TOP** (shown), **GLASS** (hidden). A trailing **⚙** button opens Toolbar Settings. Per-button visibility is configurable (SHELL-071). |
| SHELL-022 | P0 | A button's tooltip shows its name and current hotkey, for example "Always on Top (Alt+Z)". |
| SHELL-023 | P0 | Buttons with sub-options show a small **▾ dropdown**: TOP → "Disable when maximized"; PIP → "Show original window", "Show Crop button"; GLASS → Smart Transparency popup (GLASS-030). In PiP mode an **INTERACT** button appears, with ▾ → "Read mode", "Smart drag". |
| SHELL-024 | P0 | Clicking a button toggles the feature on the target and reflects the new state immediately. If the action fails, the button reverts and a non-modal notification explains why. |
| SHELL-025 | P1 | When a PiP view is at least 220×140 DIP, the arrow and toolbar are also available on the PiP view and act on the PiP's target. The toolbar there shows PIP (exit), INTERACT, CROP and TOP. |
| SHELL-026 | P1 | Setting **Toolbar enabled** (default on). When it is off, no arrow is shown and only hotkeys work. The hotkey "Temporarily disable toolbar" toggles the arrow until it is pressed again or the app restarts. |
| SHELL-027 | P2 | Toolbar **themes**: Default Dark and Light. They follow the system theme by default. |

## Hotkeys

| ID | Pri | Requirement |
|---|---|---|
| SHELL-030 | P0 | Global hotkeys via `RegisterHotKey` on a dedicated message-only window. They act on the **foreground** window, or the foreground PiP's target where noted. |
| SHELL-031 | P0 | Defaults: Toggle AOT **Alt+Z**; Toggle PiP **Alt+Q**; Toggle Interact **Alt+1**. Unbound by default: Disable AOT for all, Toggle Glass, Crop (native), Choose crop region (PiP), Minimize all PiPs keep views, Minimize active PiP keep view, Temporarily disable toolbar. |
| SHELL-032 | P0 | Hotkeys page: rows grouped by feature, each with a **key-capture box** ("None" when unbound) and a **clear** button. Capture rejects modifier-only chords and warns on conflicts, both internal and "already registered by another app". |
| SHELL-033 | P1 | Setting **Show notification when toggling AOT by hotkey** (default **off**). |
| SHELL-034 | P0 | Hotkeys must not fire while a fullscreen game is detected and game-mode suppression is on (SHELL-055). |

## Tray icon & menu

| ID | Pri | Requirement |
|---|---|---|
| SHELL-040 | P0 | The tray icon is always present while running. Left-click opens Settings. Right-click menu: **Settings**, separator, **Minimize all PiPs** (PIP-074), **Minimize & close all PiPs** (PIP-075), **Disable Always on Top for all windows**, separator, **Pause toolbar** (check), separator, **Exit**. |
| SHELL-041 | P0 | **Exit** restores every target: removes topmost Overpane set, exits all PiPs (un-hiding originals), turns off glass (restoring transparency). Then it releases hooks and hotkeys and quits. |

## Exclusions & game mode

| ID | Pri | Requirement |
|---|---|---|
| SHELL-050 | P1 | Setting **Mode**: *Process all except listed* (default) or *Process only listed*. Each list entry is an executable name (with or without `.exe`, case-insensitive) or a full path (case-insensitive), optionally followed by `|WindowClass` (case-sensitive, as in Win32). Excluded windows get no arrow, and hotkeys do nothing on them. "Process only listed" with an empty list processes nothing, without crashing (ref #275). |
| SHELL-051 | P1 | Settings UI to add a program by picking a running window, or by browsing to an exe. |
| SHELL-055 | P1 | **Game mode detection** (default on). While a fullscreen exclusive or borderless-fullscreen app is foreground (`SHQueryUserNotificationState` or a monitor-covering check), suppress the arrow, toolbar, notifications and dialogs. |

## Elevation (admin targets)

| ID | Pri | Requirement |
|---|---|---|
| SHELL-060 | P0 | Detect whether a target runs at higher integrity than Overpane. UIPI blocks changing such windows, so `SetWindowPos` and similar calls fail. |
| SHELL-061 | P1 | When the user enables a feature on an elevated target from the toolbar, launch the **elevated helper** (`Overpane.exe --elevated-helper`) through UAC, then perform the action through it. Overpane does not restart. |
| SHELL-062 | P1 | When the request comes from a hotkey, first show Overpane's own confirmation ("This window runs as administrator. Allow Overpane to control it?"), then follow SHELL-061. |
| SHELL-063 | P1 | The helper stays alive while any elevated target is managed, talks to the main process over an authenticated named pipe (per-session random name and token), and exits when idle or when the main process exits. |
| SHELL-064 | P1 | If UAC is declined, the button reverts and shows a notification. No retry loop. |

## Settings

| ID | Pri | Requirement |
|---|---|---|
| SHELL-070 | P0 | Settings window: WPF, Fluent styling, light and dark following the system theme, left navigation. Pages: **General**, **Toolbar**, **Hotkeys**, **Always on Top**, **PiP & Crop**, **Glass**, **Exclusions**, **About**. |
| SHELL-071 | P0 | Toolbar page: a live **Toolbar preview**; **Buttons and hotkeys** (per-button toggle plus hotkey capture); Hover time slider; arrow position, color, thickness and drag lock; integrate-with-minimize; toolbar enabled. |
| SHELL-072 | P0 | Settings are persisted as JSON at `%APPDATA%\Overpane\settings.json` (portable mode: next to the exe if `portable.flag` exists). Writes are **atomic** (write temp, then replace). Unknown fields are preserved. Corrupt files are backed up and replaced with defaults, with a notification. |
| SHELL-073 | P0 | Every setting change applies **live**, without restart. |
| SHELL-074 | P1 | Settings carry a schema `version`, and migrations run on load. |

## Crash safety & recovery

| ID | Pri | Requirement |
|---|---|---|
| SHELL-080 | P0 | Before Overpane changes any target state, it records the change and the original values in a **window-state journal** (`%LOCALAPPDATA%\Overpane\journal.json`, atomic writes). Recorded changes: hidden for PiP, moved off-screen, alpha/layered applied, topmost set, taskbar tab removed. The entry is cleared when the change is reverted. |
| SHELL-081 | P0 | A **watchdog process** (`Overpane.exe --watchdog <pid>`) is started by the main process. If the main process dies unexpectedly, the watchdog replays the journal to restore every target, then exits. |
| SHELL-082 | P0 | On startup, if the journal is non-empty (for example after a power loss), restore the listed windows that still exist, then clear the journal. |
| SHELL-083 | P0 | A global exception handler (dispatcher, AppDomain, TaskScheduler) logs the error, restores targets per the journal if the error is fatal, and shows an error dialog with details and a "Copy details" button. |
| SHELL-084 | P0 | Graceful shutdown on logoff or shutdown (`WM_QUERYENDSESSION`/`WM_ENDSESSION`) performs SHELL-041. |
| SHELL-085 | P1 | Single instance: a second launch signals the first one to open Settings, then exits. |

## Misc

| ID | Pri | Requirement |
|---|---|---|
| SHELL-090 | P1 | Setting **Start with Windows** (default on after first run), via the `HKCU\…\Run` key. |
| SHELL-091 | P2 | **Save window configuration**: per-app remembered state (AOT, PiP size/position, crop rect, glass settings), applied when a matching window appears. Exposed in the toolbar ⚙ menu as "Remember for this app" / "Forget". |
| SHELL-092 | P1 | First-run **Quick start** page explaining the arrow, the toolbar and the default hotkeys, with toggles for the main defaults. |
