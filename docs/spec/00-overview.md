# 00 — Product overview, scope, and non-functional requirements

Overpane is a Windows desktop utility. It reimplements three window-management features with behavioral parity to WindowTop 5.32:

1. **Always on Top**: pin any window above all others, with a highlight border. See [02-always-on-top.md](02-always-on-top.md).
2. **PiP & Crop**: turn any window, or a cropped region of it, into a floating, interactive, live thumbnail. See [03-pip-and-crop.md](03-pip-and-crop.md).
3. **Glass Mode**: make a window's background see-through while text and images keep their own opacity. See [04-glass-mode.md](04-glass-mode.md).

The shared shell that exposes these features is specified in [01-shell.md](01-shell.md): the title-bar arrow and toolbar, tray, hotkeys, settings, exclusions, elevation, and crash safety.

The evidence behind these specs is in [../research/reference-behavior.md](../research/reference-behavior.md).

## How to read the specs

- Each requirement has a stable **ID**, such as `AOT-012`. Code, tests, commits and `docs/ROADMAP.md` refer to these IDs.
- **Priority:**
  - **P0** is needed for parity. The feature is not done without it.
  - **P1** is part of parity but can follow the first working version.
  - **P2** is stretch or polish.
- **Ref** points to the evidence in the research doc, for example `§3.2`. **Ours** marks our own decision.
- Requirements say *what* must happen. *How* lives in [../architecture.md](../architecture.md) and `docs/adr/`.
- **Changing a requirement:** edit the spec in the same PR as the code, and note it in `docs/agent/WORKLOG.md`.

## Glossary

| Term | Meaning |
|---|---|
| **Target window** | The top-level window (HWND) of another application that a feature acts on. |
| **Arrow** | The small chevron tab Overpane draws on the target's title bar. Hovering it opens the toolbar. |
| **Toolbar** | The floating bar of feature buttons that expands from the arrow. |
| **Topmost / AOT** | Always on Top: the window has `WS_EX_TOPMOST` and sits in the topmost z-band. |
| **Highlight border** | Overpane's overlay frame drawn around topmost windows. |
| **PiP view** | Overpane's floating, always-on-top window that displays a live thumbnail of the target. |
| **Source region** | The rectangle of the target shown in the PiP. This is the whole window, or the crop region. |
| **Hidden original** | A target that is invisible to the user while it is in PiP, but still renders and still accepts routed input. |
| **Interact mode** | Mouse and keyboard input on the PiP view is delivered to the target. |
| **Glass overlay** | Overpane's click-through window that shows the processed (glass) rendering of a target. |
| **Layers (glass)** | The per-pixel classification into Background, Text/Shapes, and Images. |

## In scope / out of scope

**In scope:**
- The three features above.
- The shell parts those features need.
- x64 and ARM64.
- Windows 10 2004 (build 19041) and later, and Windows 11.
- English UI with localizable resources.

**Out of scope:**
- Anchors, the standalone Opacity feature, Dark Mode.
- Licensing, trials, Pro gating, store packaging, auto-update.
- Translations.
- Windows 7/8 and 32-bit.

These may become future work, but no requirement may depend on them.

**Captured future work (not scheduled):** Workspaces, which saves, restores and transfers windows and browser tabs between PCs. See [05-workspaces.md](05-workspaces.md). The parity scope above doesn't depend on it.

## Non-functional requirements

| ID | Pri | Requirement |
|---|---|---|
| NFR-001 | P0 | **Never lose a window.** No crash, kill, or power loss may leave a target hidden, transparent, off-screen, or stuck topmost without a recovery path. See SHELL-080…085. |
| NFR-002 | P0 | **Per-monitor DPI v2 correct.** All overlays, PiP views, borders and toolbars are positioned pixel-exact on mixed-DPI multi-monitor setups, including windows that straddle monitors. |
| NFR-003 | P0 | **Idle cost.** With no feature active: < 0.5% CPU on a 4-core machine, and < 60 MB private working set (target ≤ 30 MB). Work is event-driven (WinEvent hooks), with no polling loops faster than 1 Hz while idle. |
| NFR-004 | P0 | **Responsiveness.** Toolbar appears within hover-time + 50 ms. AOT toggle takes effect in < 50 ms. PiP appears in < 200 ms. Border tracks window drags with no visible lag at 60 Hz. |
| NFR-005 | P0 | **Glass performance.** At 1080p on integrated graphics: ≥ 30 fps processing and < 1 frame of added input latency to the target. Rendering is suspended when the target is occluded, minimized, or cloaked. |
| NFR-006 | P0 | **No interference.** Overpane's own windows never steal focus unexpectedly. They never appear in Alt+Tab, never show taskbar buttons except as specified (PIP-070), and are excluded from screen capture where specified. |
| NFR-007 | P0 | **Robust to target churn.** Targets that close, crash, hang, change DPI, change virtual desktop, or go fullscreen are handled without exceptions or orphan overlays. |
| NFR-008 | P1 | **Elevated targets** are fully supported via the elevation flow (SHELL-060…064). |
| NFR-009 | P1 | **Accessibility.** The settings UI is keyboard-navigable and screen-reader labeled. Toolbar buttons have accessible names. |
| NFR-010 | P0 | **Diagnostics.** Structured log file with rotation. A global exception handler shows a details dialog and writes a crash report, without silent crashes. |
| NFR-011 | P1 | **Startup.** Cold start to tray icon in < 1.5 s. Optionally start with Windows (SHELL-090). |
| NFR-012 | P0 | **Testability.** Pure logic (geometry, mapping, state machines, settings, classification math) lives in `Overpane.Core` and is unit-tested without Windows APIs. |
