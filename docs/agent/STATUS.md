# STATUS

> **Overwrite this file at the end of every session.** It must always describe *now*. History goes in WORKLOG.md.

- **Last updated:** 2026-11-02
- **Milestone:** M1 Platform & shell backbone is **code complete** on branch `feat/m1-platform-shell`. It is **not pushed** and has no PR yet.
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
1. **Manual check (user):** right-click the tray icon (it may be in the overflow) → menu items present → **Exit**. Then confirm `data\logs\watchdog.log` says "exited cleanly".
2. Push `feat/m1-platform-shell`, open a PR, and get CI green (the CI test step now uses `dotnet test --solution`).
3. Update `docs/architecture.md`: the solution layout now has Core/{Journal,Windows,Startup,Diagnostics}, Platform/{Windows,Hotkeys,Recovery}, App/{Recovery,Shell/Hotkeys,Shell/Settings}, and tests/Overpane.Platform.Tests.
4. M2: SPIKE-07 (border z-order), then AOT-001…021 and the arrow/toolbar (SHELL-010…024).

## Blockers / open questions for the user
- WindowTop and the NVIDIA Overlay hold Alt+Z and Alt+1 on this PC, so those defaults show "in use by another app". Quit WindowTop before manual testing.

## Verification state
- Not verified: tray Exit (clean-shutdown marker) live, cloak events, elevated windows, mixed DPI, the light theme of the Settings window.
