# Architecture

> Keep this document true. If you change how components fit together, update it in the same PR.
> Decisions and their rationale live in `docs/adr/`. This file describes the *current* shape.

## Technology

| Concern | Choice | ADR |
|---|---|---|
| Language/runtime | C# 14, .NET 10 (LTS), `net10.0-windows10.0.22621.0`, min OS 10.0.19041 | 0002 |
| UI | WPF (settings, toolbar, PiP chrome, popups) + raw Win32 layered windows for high-frequency overlays | 0002 |
| Win32 interop | `Microsoft.Windows.CsWin32` source-generated P/Invoke (`NativeMethods.txt`) | 0002 |
| PiP rendering | DWM thumbnails (`DwmRegisterThumbnail`) | 0003 |
| Glass rendering | Windows.Graphics.Capture → D3D11 compute (Vortice) → per-pixel-alpha overlay | 0004 |
| Crash safety | Window-state journal + watchdog process | 0005 |
| Elevated targets | On-demand elevated helper over authenticated named pipe | 0006 |
| Tray | `H.NotifyIcon.Wpf` | 0002 |
| Settings | System.Text.Json (source-generated), atomic file writes | 0002 |
| Tests | xUnit v3 (`Overpane.Core.Tests`); manual acceptance matrices in specs | 0002 |

## Solution layout

```
Overpane.slnx
src/
  Overpane.Core/        net10.0. Pure logic, no Windows APIs. Fully unit-tested.
    Geometry/           Rect/Point/Size math, PiP fit/letterbox, point mapping, crop normalization
    Hotkeys/            KeyChord, VirtualKeys, HotkeyAction catalog, HotkeyValidator (conflicts)
    Settings/           Settings model + defaults (single source of truth), SettingsStore (atomic JSON),
                        SettingsService (live updates), SettingsMigrator
    Startup/            LaunchOptions (normal / --watchdog / --restore-all / --elevated-helper), AppPaths
    Diagnostics/        RollingFileLoggerProvider
    Journal/            JournalEntry, WindowJournal (write-ahead, atomic), JournalRules (revert order)
    Windows/            WindowIdentity, WindowSnapshot, EligibilityRules, ExclusionList,
                        WinEvent normalization, LocationChangeCoalescer
    Glass/              (M4) CPU reference of the classification/compose math (GLASS-023)
  Overpane.Platform/    net10.0-windows. Win32/DWM/UIA/WGC interop and window primitives. No WPF.
    NativeMethods.txt   CsWin32 API list (generated sources: obj/<cfg>/<tfm>/generated)
    Windows/            WindowIdentityQuery, WindowInspector, WindowTracker, IWindowMutator/WindowMutator,
                        NativeWindowState, JournalReverter, JournalReplayer
    Recovery/           Watchdog (wait for main process, replay journal on abnormal exit)
    Hotkeys/            HotkeyNative (RegisterHotKey wrapper, MOD_NOREPEAT, 1409 mapping)
    Overlays/           (M2) Layered-window primitives (border frame, click-through overlay)
    Dwm/                (M3) Thumbnail wrapper, iconic thumbnails (taskbar previews)
    Elevation/          (M5) Integrity checks, helper launch, pipe protocol
  Overpane.Rendering/   (M4) WGC capture, D3D11 device mgmt, HLSL compute passes, presenter
  Overpane.App/         WPF WinExe. Program (launch-mode dispatch), App, AppHost (composition root).
    Diagnostics/        CrashHandler, ErrorDialog
    Recovery/           RecoveryCoordinator, WatchdogMode, RestoreAllMode
    Shell/              TrayController, SingleInstance
    Shell/Hotkeys/      HotkeyService (message-only window, live re-registration, suspend/resume)
    Shell/Settings/     SettingsWindow(+Host), HotkeyCaptureBox, Pages/ (General, Hotkeys, About, placeholders)
    Features/           (M2+) AlwaysOnTop/, Pip/, Glass/
tests/
  Overpane.Core.Tests/      Pure-logic unit tests
  Overpane.Platform.Tests/  Real-window integration tests (TestWindow helper; never touch other apps' windows)
spikes/                 (branch-only) throwaway experiments for docs/research/spikes.md
```

**Dependency rule:** `App → Platform → Core`, and `App → Rendering → Platform/Core`. `Core` references nothing Windows-specific. `Platform` has no WPF types.

## Process model

```
Overpane.exe (main, medium IL) ──spawns──► Overpane.exe --watchdog <pid>
        │                                   (waits on process handle; on abnormal exit
        │                                    replays journal.json to restore targets)
        └──on demand (UAC)──► Overpane.exe --elevated-helper <pipe> <token>
                              (high IL; performs SetWindowPos/thumbnail/etc. on elevated targets)
```

## Runtime structure (main process)

```
                 ┌───────────────────────── UI thread (WPF Dispatcher) ─────────────────────────┐
WinEvent hooks ─►│ WindowTracker ──events──► FeatureHost ──► AlwaysOnTopFeature ──► BorderOverlay │
(out-of-context) │      │                        │      ──► PipFeature ─────────► PipView (WPF)  │
                 │      │                        │      ──► GlassFeature ───────► GlassOverlay   │
RegisterHotKey ─►│ HotkeyService ──commands──────┘                                      ▲        │
                 │ ArrowController / Toolbar ──commands──► FeatureHost                  │        │
                 │ SettingsService (live) ──changes──► features                         │        │
                 │ WindowJournal (write-before-change)                                  │        │
                 └──────────────────────────────────────────────────────────────────────┼────────┘
                   Glass workers (1 thread / target): WGC frames → D3D11 passes → present ┘
                   Auto-move detector (background): monitor capture → occupancy grid → moves
```

- **WindowTracker:** one set of `SetWinEventHook(WINEVENT_OUTOFCONTEXT)` hooks, registered on the UI thread so callbacks arrive through its message loop. It normalizes raw events into typed events: `Foreground`, `MovedOrResized`, `Minimized`, `Restored`, `Shown`, `Hidden`, `Destroyed`, `Cloaked`, `Uncloaked`, `TitleChanged`, `ZOrderChanged`. Location events are coalesced per HWND per frame.
- **FeatureHost:** owns per-target state (`TargetState` keyed by HWND plus process start time, to survive HWND reuse) and routes commands (toolbar, hotkey, tray, context menu) to features. It is the single place that decides whether an action needs elevation.
- **Feature contract:**
  - `IsActive(target)`, `Enable(target)`, `Disable(target)`, `OnTargetEvent(target, evt)`, `DisableAll()` (used by Exit and by recovery).
  - Features never call each other directly. Interactions such as AOT+Glass or AOT+PiP are coordinated through `FeatureHost` z-order requests.
- **Journal** (SHELL-080):
  - Every mutation of a foreign window goes through `WindowMutator`.
  - `WindowMutator` first writes the inverse operation to the journal, then applies the change.
  - Reverting applies the inverse and removes the entry.
- **Overlays:** border frames and glass overlays are raw Win32 layered windows, not WPF. Position updates are cheap `SetWindowPos`/`DeferWindowPos` calls inside the same WinEvent callback, to minimize lag.

## Key flows

**Always on Top (toggle)**
1. Hotkey or toolbar sends a command to `FeatureHost` with the foreground HWND.
2. Eligibility and elevation checks run.
3. `WindowMutator.SetTopmost(hwnd, true)` journals, then calls `SetWindowPos(HWND_TOPMOST)`.
4. `BorderOverlay` is created, sized to `DWMWA_EXTENDED_FRAME_BOUNDS`, and z-ordered just above the target.
5. Tracker events drive border move/hide/show.
6. The watchdog timer re-asserts topmost.

**PiP (enter)**
1. Journal the original placement and styles.
2. Create the `PipView` (topmost tool window).
3. `DwmRegisterThumbnail(pipView, target)` with source region `rcSource`.
4. Hide the original (SPIKE-01 mechanism) and remove its taskbar tab.
5. Interact mode attaches an `InputRouter` (SPIKE-02).
6. Exit reverses the steps in the opposite order.

**Glass (enable)**
1. Journal.
2. Create the `GlassOverlay`.
3. Start the worker: WGC session → four compute passes → present.
4. After the first present, make the target transparent (SPIKE-03).
5. Occlusion and minimize events suspend or release the worker.

## Cross-cutting rules
- **DPI:** the process is Per-Monitor-V2. All geometry crossing component boundaries is in **physical pixels** with an explicit `Dpi` where needed. Convert to DIPs only inside WPF views.
- **Never block on foreign windows:** use `SendMessageTimeout` (≤ 100 ms, `SMTO_ABORTIFHUNG`) and async `SetWindowPos` flags where possible. A hung target must not hang Overpane.
- **Exclusions:** Overpane's own windows are always ineligible, and are excluded from capture via `WDA_EXCLUDEFROMCAPTURE` where relevant.
- **Logging:** `Microsoft.Extensions.Logging` to a rolling file in `%LOCALAPPDATA%\Overpane\logs`. Include HWND, process name and requirement ID in feature logs.
