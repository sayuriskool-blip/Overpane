# Roadmap

Milestones run in order. A milestone is **done** when every P0 item in it is checked, its acceptance tests (in the spec files) pass on Windows 11 and Windows 10, and CI is green.

Check items off **in the same PR** that completes them. Current focus and progress notes live in [`agent/STATUS.md`](agent/STATUS.md).

Legend: `[ ]` todo · `[~]` in progress · `[x]` done · `(P1)`/`(P2)` priority if not P0.

---

## M0 — Foundation ✅
- [x] Research the reference behavior (`research/reference-behavior.md`)
- [x] Feature specs with IDs and acceptance tests (`spec/`)
- [x] Architecture, ADRs 0001–0006, spike plan
- [x] Agent operating files (`AGENTS.md`, `CLAUDE.md`, `docs/agent/*`, `.claude/`)
- [x] Solution skeleton: Core / Platform / App / Core.Tests, CPM, analyzers, CI on `windows-latest`
- [x] Settings model with reference defaults, plus unit tests

## M1 — Platform & shell backbone ✅
- [x] Logging (rolling file) + global exception handler + error dialog (NFR-010, SHELL-083)
- [x] Single instance + "open settings" signal (SHELL-085)
- [x] `WindowTracker` with WinEvent hooks + coalescing (SHELL-003)
- [x] Eligibility rules (SHELL-001, SHELL-002) + unit tests for the pure parts
- [x] `WindowMutator` + journal + startup replay (SHELL-080, SHELL-082)
- [x] Watchdog process (SHELL-081) + automated crash-simulation test (replaces the kill-test script)
- [x] `Overpane.exe --restore-all` CLI: replay the journal manually (developer safety net, AGENTS.md §8)
- [x] `HotkeyService` (SHELL-030, SHELL-031) + chord capture control (SHELL-032)
- [x] Tray icon + menu (SHELL-040), Exit restores everything (SHELL-041), session end (SHELL-084)
- [x] `SettingsService`: load/save/atomic/live-apply/migrations (SHELL-072…074)
- [x] Settings window shell with navigation + General page (SHELL-070) (P1 pages filled per feature)

## M2 — Always on Top + arrow/toolbar
- [ ] SPIKE-07: border z-order strategy → `KNOWLEDGE.md`
- [ ] Toggle via hotkey/command (AOT-001, AOT-002, AOT-003), disable-all (AOT-004)
- [ ] Border overlay: draw, track, DPI, rounded corners, hide/show rules (AOT-010…016)
- [ ] Disable when maximized + default (AOT-020, AOT-021)
- [ ] Topmost watchdog (AOT-030), journal integration (AOT-032)
- [ ] Arrow: placement, tracking, hover → toolbar (SHELL-010, SHELL-011, SHELL-020)
- [ ] Toolbar buttons, state, tooltips with hotkeys, ▾ sub-menus (SHELL-021…024)
- [ ] Always on Top settings page + Toolbar settings page (SHELL-071)
- [ ] (P1) AOT-005, AOT-017, AOT-018, AOT-033, AOT-034, SHELL-012…015, SHELL-026
- [ ] AOT acceptance matrix passes

## M3 — PiP & Crop
- [ ] SPIKE-01 hidden original · SPIKE-02 input routing · SPIKE-05 taskbar · SPIKE-06 crop detection
- [ ] PiP lifecycle + DWM thumbnail + exact restore (PIP-001…008)
- [ ] PiP view chrome: border, title bar, move/snap, resize, keep ratio, DPI, no Alt+Tab (PIP-010…016)
- [ ] Hidden-original mechanism + show-original mode (PIP-020…023)
- [ ] Context menu (PIP-030), click semantics, hover preview, live preview toggle (PIP-035…037)
- [ ] Interact: routing, cursor mirroring, smart drag, read mode, app list (PIP-040…046)
- [ ] Minimize to taskbar with badge icon + live/crop-highlight previews (PIP-070…075)
- [ ] Crop selector UI + action bar + crop math (CROP-001…007, CROP-009)
- [ ] PiP & Crop settings page
- [ ] (P1) Edit crop from native (CROP-008), Detect regions (CROP-010), Auto-move (PIP-050…052), PIP-045, PIP-047
- [ ] (P2) CROP-011, PIP-017
- [ ] PiP acceptance matrix passes

## M4 — Glass Mode
- [ ] SPIKE-03 target invisibility · SPIKE-04 blur → finalize ADR-0004
- [ ] `Overpane.Rendering` project: device mgmt, WGC capture, presenter
- [ ] CPU reference classifier + golden-image tests (GLASS-023)
- [ ] Four compute passes (GLASS-021), WARP fallback (GLASS-022), frame pacing (GLASS-025)
- [ ] Overlay window + tracking + exact restore (GLASS-001…004, GLASS-010…012)
- [ ] Smart Transparency popup + Glass settings page (GLASS-030…032)
- [ ] Occlusion/minimize/cloak suspension, DPI, device-lost recovery (GLASS-050…053)
- [ ] (P1) Blur (GLASS-040, GLASS-041), GLASS-013
- [ ] Glass acceptance matrix passes

## M5 — Elevation, exclusions, polish
- [ ] Elevated helper + pipe protocol + UAC flows (SHELL-060…064, AOT-031, PIP-047)
- [ ] Exclusions (SHELL-050, SHELL-051), game mode (SHELL-055)
- [ ] Start with Windows (SHELL-090), Quick start (SHELL-092)
- [ ] (P2) Save window configuration (SHELL-091), toolbar themes (SHELL-027)

## M6 — Hardening & release
- [ ] Perf budget verification (NFR-003…005) with recorded numbers in `KNOWLEDGE.md`
- [ ] ARM64 build + smoke test
- [ ] Packaging: portable zip + installer (decide via ADR)
- [ ] Full parity review against `research/reference-behavior.md`, fixing every gap or recording it as a deliberate deviation
- [ ] v1.0.0 release notes

## Later — owner's ideas (not scheduled)
Not part of v1.0 parity. Don't start any of these until the owner asks.
- [ ] Workspaces: save, restore and transfer windows, positions and browser tabs between the laptop and the desktop (WKS-001…008, [`spec/05-workspaces.md`](spec/05-workspaces.md)). Answer the spec's open questions with the owner first, and evaluate PowerToys Workspaces (MIT) for reuse.
