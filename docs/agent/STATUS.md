# STATUS

> **Overwrite this file at the end of every session.** It must always describe *now*. History goes in WORKLOG.md.

- **Last updated:** 2026-11-02
- **Milestone:** M1 Platform & shell backbone is **complete** (PR #1, CI green, merged into `main`). **Next: M2 Always on Top + arrow/toolbar.**
- **Local toolchain:** .NET SDK 10.0.403 in `%LOCALAPPDATA%\Microsoft\dotnet`. Set `DOTNET_ROOT` and `PATH` to it before building.

## Now
- **Tests:** 230 (229 pass; 1 foreground test skips under the Windows foreground lock). The Release build has zero warnings.
- **Working:** settings service (live apply), rolling logs, crash handler, launch modes, single instance, window journal + `WindowMutator` + startup replay + watchdog + `--restore-all`, window tracker + eligibility, hotkey service, Settings window (General / Hotkeys / About), tray menu skeleton.
- **Verified in the real app (portable mode):**
  - startup and logging;
  - the watchdog spawns, and after a forced kill it detects the crash and replays the journal;
  - foreground events are logged with eligibility;
  - the second launch opens Settings;
  - hotkey conflicts are reported.

## Next (in order)
1. M2: SPIKE-07 (border z-order strategy). Record the result in `docs/research/spikes.md` and KNOWLEDGE.
2. M2: AOT-001…004 (toggle, hotkey Alt+Z, disable-all) through `IWindowMutator`. Async topmost must stay re-asserted after style writes (see KNOWLEDGE.md).
3. M2: highlight border overlay AOT-010…016, then disable-when-maximized AOT-020/021 and the topmost watchdog AOT-030.
4. M2: arrow + toolbar SHELL-010/011/020…024, then the Toolbar and Always on Top settings pages.

## Paused / parked
- **M2 is paused** at the owner's request (2026-11-02). Resume from `main` when asked.
- **`special/chatgpt-glass`** is the separate RRStudio build (ChatGPT in a see-through WebView2 window), released as v1.0.0 in the private `RRStudio` repo. Never merge it into `main`.
- **Future idea:** Workspaces (`docs/spec/05-workspaces.md`). It has open questions for the owner and isn't scheduled.

## Blockers / open questions for the user
- WindowTop and the NVIDIA Overlay hold Alt+Z and Alt+1 on this PC, so those defaults show "in use by another app". Quit WindowTop before manual testing.

## Verification state
- Verified by the user on 2026-11-02: tray icon, left-click opens Settings, menu, Exit. The watchdog logged "exited cleanly" and the marker was written.
- Not verified: cloak events, elevated windows, mixed DPI, the light theme of the Settings window, Windows 10.
