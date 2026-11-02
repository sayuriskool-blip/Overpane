# 0005 — Crash safety: write-ahead window journal + watchdog process

- **Status:** Accepted
- **Date:** 2026-11-02
- **Requirements:** NFR-001, SHELL-080…084, AOT-032, PIP-008

## Context
PiP hides other apps' windows and Glass makes them transparent. If Overpane dies at the wrong moment, the user's windows could be left invisible or stuck. The reference app ships a recovery process for exactly this reason.

## Decision
- **Write-ahead journal.** Every change to another app's window goes through `WindowMutator`.
  - Before applying a change, `WindowMutator` appends the operation that undoes it to `%LOCALAPPDATA%\Overpane\journal.json`. Each entry records the HWND, process id, process start time, and the original values.
  - Writes are atomic: write a temp file, then `File.Replace`.
  - Reverting a change applies the undo operation and removes the entry.
- **Watchdog process.** The main process starts `Overpane.exe --watchdog <pid>`.
  - The watchdog opens a `SYNCHRONIZE` handle to the main process and waits on it.
  - If the main process exits without writing its "clean-shutdown" marker, the watchdog replays the journal and then exits.
  - On a clean exit there is nothing to do: the main process has already reverted everything and cleared the journal.
- **Replay on startup.** If the journal is not empty when Overpane starts, replay it first. This covers power loss and a killed watchdog.
- **Replay is idempotent.** Before touching an HWND, replay checks that it still belongs to the same process instance (pid plus start time).

## Consequences
- Every feature must use `WindowMutator`. Calling `SetWindowPos` or `SetWindowLong` directly on another app's window blocks review (see `AGENTS.md`).
- A small extra process (about 10 MB) runs alongside the main one.
