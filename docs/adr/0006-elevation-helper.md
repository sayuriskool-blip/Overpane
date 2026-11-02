# 0006 — Elevated targets via on-demand elevated helper

- **Status:** Accepted
- **Date:** 2026-11-02
- **Requirements:** SHELL-060…064, AOT-031, PIP-047, NFR-008

## Context
UIPI stops a medium-integrity process from changing windows that belong to a high-integrity process. That blocks `SetWindowPos`, `SetWindowLong`, and message injection.

Running Overpane elevated all the time is not acceptable:
- It could not auto-start without a Task Scheduler workaround.
- It would expose a larger attack surface.

The reference app requests elevation only when it is needed, and does not restart.

## Decision
- **Detecting elevation.** Read the target's integrity level with `OpenProcessToken` and `TokenIntegrityLevel`. If the token cannot be opened, treat an access-denied error as elevated.
- **Starting the helper.** The first time elevation is needed, launch `Overpane.exe --elevated-helper <pipeName> <token>` using `ShellExecuteEx` with the `runas` verb.
- **Connecting.** The main process creates a named pipe and the helper connects to it:
  - the pipe name is random per session;
  - a 256-bit token authenticates the helper;
  - the pipe's ACL allows only the current user's SID.
- **What the helper may do.** It runs only a **closed set** of window operations: topmost, placement, layered alpha, thumbnail-related styles, and input positioning. It acts only on HWNDs it has verified are elevated. It never accepts arbitrary commands or paths.
- **Shutdown.** The helper exits when the main process exits, or after 10 minutes with no elevated targets.

## Consequences
- The journal must record which process made each change. Replaying elevated entries needs elevation: the watchdog asks once, and if the user declines it leaves those entries in place and logs them.
- The protocol is versioned. Both sides are built from the same exe, so their versions always match.
