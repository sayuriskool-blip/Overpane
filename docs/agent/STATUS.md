# STATUS

> **Overwrite this file at the end of every session.** It must always describe *now*. History goes in WORKLOG.md.

- **Last updated:** 2026-11-02
- **Milestone:** M0 Foundation is complete. **Next: M1 Platform & shell backbone.**
- **CI:** see the badge in README. The first run validates the skeleton build.

## Now
- The repo is bootstrapped:
  - research, specs (SHELL/AOT/PIP/CROP/GLASS/NFR), architecture, ADRs 0001–0006, spike plan, agent files;
  - a solution skeleton (Core/Platform/App/Core.Tests) with reference defaults encoded in `Overpane.Core/Settings` and tested.
- The app currently starts to a tray icon with **Exit** only. No features are implemented yet.

## Next (in order)
1. **Local toolchain:** install the .NET 10 SDK on the dev machine (`winget install Microsoft.DotNet.SDK.10`). Run `dotnet build` and `dotnet test` locally.
2. M1: logging + global exception handler (NFR-010, SHELL-083).
3. M1: `WindowTracker` (SHELL-003) and eligibility (SHELL-001/002).
4. M1: `WindowMutator` + journal + watchdog + `--restore-all` (SHELL-080…082). This must land **before** any feature mutates foreign windows.
5. M1: `HotkeyService`, tray menu, `SettingsService` live-apply.
6. Start SPIKE-07 (border z-order) in parallel, because it unblocks M2.

## Blockers / open questions for the user
- None blocking. The reference ambiguities resolved as "our decision" are listed at the end of `docs/research/reference-behavior.md`; the user may override any of them.

## Verification state
- Manual acceptance tests: none run yet (no features).
- Local build: not yet run on the dev machine (no .NET SDK installed when the repo was bootstrapped). CI is the source of truth for now.
