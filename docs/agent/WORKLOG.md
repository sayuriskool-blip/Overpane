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

## 2026-11-02 — Extracted as the standalone RRStudio repo
**Agent:** Claude Code (Opus 5.5)

- **Done:**
  - Created the private repo `sayuriskool-blip/RRStudio` with fresh history.
  - Renamed: projects, namespaces and exe are RRStudio; `CGG-` became `RRS-`; ChatGlass identifiers became Studio/Branding/SiteNavigation.
  - Docs: README, docs/requirements.md, a curated KNOWLEDGE and AGENTS.
  - Copied the user's data from the `OverpaneChatGlass` app-data folders to `RRStudio`, including the settings keys. The old folders are kept as a backup.
  - Installed `RRStudio.exe`; the previous build was set aside as `Programs/RRStudio.previous-build`.
- **Verified:** 368 tests. The installed app starts signed in with its settings, and the taskbar shows "RRStudio".

## 2026-11-02 — Uploaded images: square, grayscale, translucent (CGG-028)
**Agent:** Claude Code (Opus 5.5) · **Branch:** `special/chatgpt-glass`

- **Done:** CSS for `[aria-label="User attachment"]` and composer images: radius 0, `grayscale(1)`, opacity 0.7.
- **Verified:** over CDP on a chat with two photo uploads, the computed styles matched and no ancestor kept rounding; screenshot confirmed. 368 tests.
- **Incident:** the agent's exit helper still used the pre-CGG-027 caption positions. It clicked Minimize, and a follow-up click landed on whatever window was underneath. The helper now uses the new positions, checked against a screenshot before clicking Exit.

## 2026-11-02 — Easier resizing (CGG-027)
**Agent:** Claude Code (Opus 5.5) · **Branch:** `special/chatgpt-glass`

- **Done:**
  - 14 DIP resize bands on all edges and 28 DIP diagonal corner handles. The logic is pure (`ResizeZones`, Core, tested); a WM_NCHITTEST hook added after WindowChrome's runs first.
  - The page is inset 14 DIP on the sides and bottom.
  - The caption strip is now 34 DIP; its buttons are 20 DIP tall, bottom-aligned and 28 DIP from the right.
- **Verified:** WM_NCHITTEST probes on the installed window at 150%: edges at 5 and 20 px give LEFT/RIGHT/TOP/BOTTOM; corners up to 40 px along either edge give the diagonal codes; caption middle gives CAPTION; buttons and page give CLIENT. 367 tests, zero warnings.

## 2026-11-02 — RRStudio look: bare composer, fewer controls, Lucida Console
**Agent:** Claude Code (Opus 5.5) · **Branch:** `special/chatgpt-glass`

- **Done:** CGG-019…026, from the user's marked-up screenshot and follow-up requests. Lucida Console everywhere; removed controls, citations and the disclaimer; a bare grayscale composer with a "_" marker and the effort button to its left; copy buttons shown only on reply hover; no scrollbars; no bold in replies; light corner marks drawn by the window.
- **Fix:** the CGG-017 rename script excluded conversation turns by `data-message-author-role`/`article`, which the site no longer uses, so it would have renamed "ChatGPT" inside replies. It now also excludes `[data-turn-key]`, the search-unit keys and code blocks.
- **Method:** the signed-in DOM was mapped through a local CDP port (WebView2 `--remote-debugging-port`, 127.0.0.1 only) and the CSS was tried live before it was built in. Every round reinstalled the copy and verified it with screenshots.
- **Verified:** 331 tests, Release with zero warnings. Not verified: a message with web citations, and the multi-line composer layout.

## 2026-11-02 — ChatGPT Glass rebranded as RRStudio
**Agent:** Claude Code (Opus 5.5) · **Branch:** `special/chatgpt-glass`

- **Done:**
  - CGG-018: the visible name is RRStudio everywhere: window/taskbar, tray, notification, Settings, About, hotkey texts, error dialogs, exe file description, install folder `Programs\RRStudio`, Start-menu shortcut.
  - New multi-size icon `Assets/rrstudio.ico`, built from the user's 45×45 PNG. Entries under 256 px are 32-bit DIBs: System.Drawing decodes small PNG-compressed icon entries as noise.
  - CGG-017: a page script replaces "ChatGPT" with "----" in the site's interface only (not in conversation turns, the composer, conversation titles or code).
  - Data folders and settings keys are unchanged, so the sign-in was kept.
- **Verified:** 312 tests, Release with zero warnings. The rename script was checked on live chatgpt.com: 3 text occurrences, the placeholder and dynamically added text were replaced. Real-app screenshots: see the special doc.

## 2026-11-02 — ChatGPT Glass special build
**Agent:** Claude Code (Opus 5.5) · **Branch:** `special/chatgpt-glass` (never merged into `main`)

- **Done:**
  - The user chose route B: a WebView2 window hosting chatgpt.com, rather than glass over the ChatGPT desktop app (route A, SPIKE-03, not run).
  - Prototype first: windowed WebView2 with a transparent default background over a WPF window. Extending the DWM frame shows the accent color on Windows 11; blur-behind with an empty region gives real per-pixel alpha (KNOWLEDGE.md).
  - Built CGG-001…016 (docs/special/chatgpt-glass.md):
    - Core: settings section, link policy, stylesheet builder, page script, default layout.
    - Platform: `OwnWindowComposition`.
    - App: `ChatGlassWindow`, `ChatGlassController`, ⋯ menu, tray.
    - Only implemented actions register hotkeys (`HotkeyCatalog.Available`).
    - Own data folder and mutex names.
  - `scripts/publish-chatgpt-glass.ps1` publishes a self-contained folder to `%LOCALAPPDATA%\Programs\ChatGPT Glass`.
- **User feedback round 1:** "everything works perfectly in terms of function". They asked for a caption strip with no background and only pin, ⋯, minimize and X as small black icons, shown only on hover (CGG-016). Done.
- **Bug found and fixed:** opening Settings crashed the Hotkeys page (KeyNotFoundException). The page refreshed rows for hotkeys this build hides. Both the page and the service now use `HotkeySettings.Available()`. The crash handler had kept the app alive.
- **Also:** the hotkey service no longer logs a summary on every unrelated settings change (zoom and placement saves).
- **Verified:** 306 tests (1 known skip), Release with zero warnings. Real app on the dev PC: see docs/special/chatgpt-glass.md § Verification.
- **Not verified:** Windows 10, mixed-DPI moves, WebView2 process-failure recovery, Google sign-in.
- **Follow-ups:** more cosmetic changes requested by the user (pending). Possibly restore the last conversation on launch.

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
