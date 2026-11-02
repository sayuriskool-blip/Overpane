# Overpane

[![CI](https://github.com/sayuriskool-blip/Overpane/actions/workflows/ci.yml/badge.svg)](https://github.com/sayuriskool-blip/Overpane/actions/workflows/ci.yml)

A Windows 10/11 utility for working with windows that overlap:

- **Always on Top:** pin any window above the others. A colored border marks pinned windows.
- **Picture in Picture & Crop:** turn any window, or just one region of it, into a small floating live view. You can keep using the window through that view.
- **Glass Mode:** make a window's background see-through while its text and images stay readable.

> **Status:** M0 foundation. The specs, architecture and project skeleton are in place, but no features work yet. See [docs/agent/STATUS.md](docs/agent/STATUS.md) and [docs/ROADMAP.md](docs/ROADMAP.md).

## How it works (target behavior)

| | Default hotkey | Toolbar |
|---|---|---|
| Always on Top | `Alt+Z` | **TOP** |
| Picture in Picture | `Alt+Q` | **PIP** |
| Interact with a PiP | `Alt+1` | **INTERACT** (on a PiP) |
| Crop | (unbound) | **CROP** (enable in settings) |
| Glass Mode | (unbound) | **GLASS** (enable in settings) |

Hover the small arrow on the active window's title bar to open the toolbar. Everything is also reachable from the tray icon and from fully configurable hotkeys.

## Building

Requirements:
- Windows 10 2004+ or Windows 11 (x64 or ARM64)
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)

```bash
dotnet build
dotnet test --solution Overpane.slnx
dotnet run --project src/Overpane.App
```

## Repository map

| Path | What |
|---|---|
| `src/Overpane.Core` | Pure logic: geometry, hotkeys, settings, journal, glass reference math. Unit-tested. |
| `src/Overpane.Platform` | Win32/DWM/WGC interop (CsWin32) and window primitives. |
| `src/Overpane.App` | WPF app: tray, settings, toolbar, PiP views, feature controllers. |
| `tests/` | Unit tests (xUnit v3). |
| `docs/spec/` | **What** to build: requirements with IDs and acceptance tests. |
| `docs/architecture.md`, `docs/adr/` | **How**, and **why**. |
| `docs/research/` | Evidence for the reference behavior, and open technical spikes. |
| `docs/agent/` | Living project memory: STATUS (now), WORKLOG (history), KNOWLEDGE (platform facts). |
| `AGENTS.md`, `CLAUDE.md`, `.claude/` | Operating manual and commands for AI coding agents. |

## Contributing

Read [AGENTS.md](AGENTS.md); it applies to humans too. Every change cites the requirement IDs it implements and updates the living docs it affects.
