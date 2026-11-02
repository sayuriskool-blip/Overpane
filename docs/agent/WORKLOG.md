# WORKLOG

> **Append-only, newest first.** One entry per session.
>
> Template:
> ```
> ## YYYY-MM-DD — <short title>
> **Agent:** <tool/model> · **Branch/PR:** <…>
> - Done: …
> - Decisions: … (ADR-NNNN if any)
> - Requirement IDs touched: …
> - Verified: … / Not verified: …
> - Follow-ups: …
> ```

## 2026-11-02 — Future feature captured: Workspaces; open-source reuse rule
**Agent:** Claude Code (Opus 5.5) · **Branch:** `docs/workspaces-idea`

- **Done:**
  - Recorded the owner's idea as a draft spec, [`spec/05-workspaces.md`](../spec/05-workspaces.md) (WKS-001…008). It saves, restores and transfers windows, positions and browser tabs between the laptop and the desktop.
  - The spec includes open questions for the owner and technical notes on reading browser tabs and on PowerToys Workspaces as a reuse candidate.
  - Added it to the ROADMAP under "Later", and to the AGENTS.md §1 and 00-overview scope notes.
- **Decisions:**
  - Workspaces is future work outside the parity scope. Nothing starts until the owner asks.
  - New standing instruction from the owner, in AGENTS.md §5 and the owner's global instructions: before building anything bigger than a small job, research open-source code that does it well, and use or adapt it when that saves time without lowering quality. Check licenses: permissive is fine; ask before copyleft.
- **Also current:**
  - `special/chatgpt-glass` holds the separate RRStudio build (WebView2 ChatGPT window), released as v1.0.0 in the private `RRStudio` repo. It never merges into `main`.
  - M2 is paused at the owner's request.
- **IDs:** WKS-001…008 (new).

## 2026-11-02 — M1 closed
**Agent:** Claude Code (Opus 5.5) · **PR:** #1 merged into `main`

- **Done:** the user ran the tray check (icon in overflow, left-click → Settings, right-click menu, Exit). The logs confirm a clean exit, hotkeys released, and the watchdog reporting "exited cleanly" with the marker written. ROADMAP M1 ✅.
- **Next:** M2 (see STATUS).

## 2026-11-02 — PR #1 CI fix: foreground test and lost-topmost race
**Agent:** Claude Code (Opus 5.5) · **Branch:** `feat/m1-platform-shell` (PR #1, Auto-fix on)

- **Done:**
  - Fixed the "Build & test (Debug)" failure. On the CI runner, a new window is already foreground after it settles, so the old foreground test never saw a transition. The test now uses two windows.
  - While making that reliable, found a real `WindowMutator` bug:
    - an extended-style write can cancel a pending async topmost request for the same window;
    - Always on Top is then silently lost while the journal says it was applied.
  - Fixed it by re-asserting the journaled topmost after style writes, and reverting topmost entries last.
  - `TestWindow` now signals ready on `Shown`, not `Load`.
- **Verified:** the Platform suite went from about 1 failure in 5 to 0 in 40 parallel runs. Full solution: 5 runs each in Debug and Release, all green.
- **CI follow-up:**
  - Diagnostics showed GitHub-hosted runners deliver `EVENT_SYSTEM_FOREGROUND` only when a window is shown, not for app-initiated activation (KNOWLEDGE.md).
  - The foreground test is now split:
    - `Foreground_event_is_reported_and_tracked` raises the real event via `NotifyWinEvent`; it runs everywhere and passed 10 of 10 runs.
    - `Real_activation_is_reported` covers end-to-end activation; it is skipped on GitHub-hosted runners with the evidence cited.
- **IDs:** AOT-002, SHELL-003, SHELL-082, ADR-0005.

## 2026-11-02 — M1 platform & shell backbone
**Agent:** Claude Code (Opus 5.5) plus 3 forked subagents in worktrees · **Branch:** `feat/m1-platform-shell` (not pushed)

- **Done:**
  - Fixed the bootstrap CI: an XML comment containing `--`, and the switch to the Microsoft.Testing.Platform runner.
  - Installed a local .NET 10 SDK.
  - Built the foundation: logging, settings service, launch modes, crash handler, single instance, tray skeleton.
  - Moved the project to `Documents\GitHub\Overpane`, because the old path exceeded MAX_PATH.
  - Forks:
    - **A:** journal + `WindowMutator` + replayer + watchdog + `--restore-all`;
    - **B:** inspector + eligibility + `WindowTracker`;
    - **C:** hotkeys + Settings window.
  - Reviewed, merged and integrated all three into AppHost, then ran the real app end to end.
- **Decisions:**
  - Watchdog logic lives in `Platform/Recovery`, so it is testable.
  - The automated crash simulation replaces the kill-test script.
  - Duplicate hotkeys are warned on both rows; the first one in catalog order keeps the chord.
  - Settings use the Fluent `ThemeMode` per window (WPF0001 suppressed).
- **IDs touched:** SHELL-001/002/003/030/031/032/040/041/050/070/072/073/074/080/081/082/083/084/085, NFR-010.
- **Verified:** 230 tests. Real-app run: watchdog crash recovery, tracker, settings, hotkeys.
- **Not verified:** tray Exit live, cloak, elevated, mixed DPI.
- **Docs:** `architecture.md` now shows the M1 layout. Added AGENTS.md §9, the owner's standing instruction on subagents: parallelize only without quality loss, and use cheaper models only where they are genuinely equivalent.
- **Follow-ups:** see STATUS "Next".

## 2026-11-02 — Project bootstrap (M0)
**Agent:** Claude Code (Opus 5.5) · **Branch:** `main` (initial commit)

- **Done:**
  - Researched WindowTop's public material for the three in-scope features:
    - the website feature pages and FAQ;
    - the GitHub README;
    - every release note from v3.2 to 5.32.6;
    - key issues (#104, #133, #303, #313, #324);
    - screenshots of the toolbar settings, hotkeys settings, crop selector, PiP context menu and Smart Transparency popup.
  - Wrote `docs/research/reference-behavior.md` (the evidence base) and the specs `docs/spec/00…04`, with stable IDs and acceptance tests.
  - Wrote the architecture doc, ADRs 0001–0006, and the spike plan (SPIKE-01…07).
  - Wrote the agent operating files: AGENTS.md, CLAUDE.md, the `docs/agent/*` files, and `.claude` commands.
  - Scaffolded the solution: Core, Platform (CsWin32), App (WPF tray), and Core.Tests (xUnit v3). Also central package management, `.editorconfig`, and CI.
- **Decisions:**
  - Product name **Overpane**, to avoid using the reference's brand.
  - Stack: .NET 10 + WPF + CsWin32 (ADR-0002).
  - PiP rendering via DWM thumbnails (ADR-0003).
  - Glass pipeline: WGC → D3D11 compute → overlay (ADR-0004, proposed).
  - Crash safety: journal + watchdog (ADR-0005).
  - Elevation via an on-demand helper (ADR-0006).
  - Reference ambiguities A1–A7 resolved; see the research doc.
- **Requirement IDs touched:** spec authoring only. Settings defaults encoded for AOT-010/011/021, PIP-003/004/011/036/037/040/043/044/050, CROP-007, GLASS-030 and SHELL-020/021/031/033/055/090.
- **Verified:** CI build and tests on `windows-latest` (see the Actions tab).
- **Not verified:** no local build, because the .NET SDK is not installed on the dev machine.
- **Follow-ups:** M1 per STATUS.md.
