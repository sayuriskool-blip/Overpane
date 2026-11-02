# Architecture Decision Records

ADRs capture **why** the architecture looks the way it does. Each decision gets one numbered file, and numbers are never reused or changed.

- **New decision:** copy [`0000-template.md`](0000-template.md) to the next number and fill it in.
- **Changing a decision:** leave the old ADR's text alone. Write a new ADR that *supersedes* it, and set the old one's status to `Superseded by NNNN`.
- **Small clarifications** (typos, links) can be edited in place.
- **Statuses:** `Proposed`, `Accepted`, `Superseded by NNNN`, `Rejected`.

| # | Title | Status |
|---|---|---|
| [0001](0001-record-architecture-decisions.md) | Record architecture decisions | Accepted |
| [0002](0002-dotnet-wpf-cswin32.md) | .NET 10 + WPF + CsWin32 stack | Accepted |
| [0003](0003-pip-dwm-thumbnails.md) | PiP rendering via DWM thumbnails | Accepted |
| [0004](0004-glass-pipeline.md) | Glass Mode pipeline: WGC → D3D11 compute → layered overlay | Proposed (pending SPIKE-03/04) |
| [0005](0005-crash-safety-journal-watchdog.md) | Crash safety: write-ahead window journal + watchdog process | Accepted |
| [0006](0006-elevation-helper.md) | Elevated targets via on-demand elevated helper | Accepted |
