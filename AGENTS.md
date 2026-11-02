# AGENTS.md — operating manual for coding agents

This is the canonical guide for any AI agent (Claude Code, Codex, Copilot, etc.) working in this repo. `CLAUDE.md` imports this file. Humans should read it too.

## 1. What this project is

**Overpane** is a Windows 10/11 utility. It reimplements, with behavioral parity, three features of the commercial app WindowTop:

| Feature | Spec |
|---|---|
| Always on Top | [docs/spec/02-always-on-top.md](docs/spec/02-always-on-top.md) |
| PiP & Crop | [docs/spec/03-pip-and-crop.md](docs/spec/03-pip-and-crop.md) |
| Glass Mode | [docs/spec/04-glass-mode.md](docs/spec/04-glass-mode.md) |

The shared shell is in [docs/spec/01-shell.md](docs/spec/01-shell.md): arrow/toolbar, tray, hotkeys, settings, elevation, crash safety.

**Scope is fixed to these three features.** Do not add Anchors, the Opacity feature, Dark Mode, licensing, or anything else unless the user explicitly asks. Record any scope change in a spec and in `docs/agent/WORKLOG.md`.

**Captured future work** (owner's ideas, not scheduled; don't start without the owner's go-ahead):
- Workspaces: save, restore and transfer windows and browser tabs between the owner's laptop and desktop. See [docs/spec/05-workspaces.md](docs/spec/05-workspaces.md).

**Clean-room rule.** We match *behavior*, using public descriptions only (see `docs/research/reference-behavior.md`).
- Never copy WindowTop's code, binaries, icons, images or prose.
- Never use its name or branding in the product.
- UI text and artwork must be our own.

## 2. Start-of-session checklist (do this every time)

1. Read [`docs/agent/STATUS.md`](docs/agent/STATUS.md) for the current milestone, what's in flight, the next steps, and blockers.
2. Skim the recent entries in [`docs/agent/WORKLOG.md`](docs/agent/WORKLOG.md).
3. Read the spec sections for the IDs you are about to touch. Check [`docs/agent/KNOWLEDGE.md`](docs/agent/KNOWLEDGE.md) for platform gotchas in that area.
4. If the work changes architecture, read [`docs/architecture.md`](docs/architecture.md) and the [ADR index](docs/adr/README.md) first.
5. If the work depends on an open spike in [`docs/research/spikes.md`](docs/research/spikes.md), do the spike first.

## 3. Living documents: which file to update, when

These files are the project's memory. **Updating them is part of the task, not optional.** Docs must be updated in the same commit or PR as the change that makes them stale.

| File | Update when | How |
|---|---|---|
| `docs/agent/STATUS.md` | End of every session, or whenever focus or blockers change | **Overwrite** the "Now / Next / Blockers" sections so it is always current. Keep it under ~60 lines. |
| `docs/agent/WORKLOG.md` | End of every session | **Append** a dated entry at the top: what was done, decisions, requirement IDs touched, follow-ups. Never rewrite old entries. |
| `docs/agent/KNOWLEDGE.md` | You learn a non-obvious platform fact (Win32/DWM/WGC/UIA quirk, app-specific behavior, perf number) | Add an entry under the right heading, with evidence: a repro, doc link, or measured number. |
| `docs/ROADMAP.md` | An item starts or finishes | Flip `[ ]` → `[~]` → `[x]`. Add items when the spec grows. |
| `docs/spec/*.md` | Required behavior changes or gets clarified | Edit the requirement in place. Keep its ID. New requirements get the next free ID. Never reuse IDs. |
| `docs/research/spikes.md` | A spike starts or resolves | Set the status and record the answer. Copy the durable facts into `KNOWLEDGE.md`. |
| `docs/adr/` | A hard-to-reverse decision is made or changed | New ADR from the template. Supersede old ones; don't silently edit them. Update the index table. |
| `docs/architecture.md` | Component boundaries, process model, or key flows change | Keep it describing the *current* state. |
| `AGENTS.md` / `CLAUDE.md` | A convention or workflow changes, or a recurring mistake should be prevented | Small, surgical edits. Note the change in WORKLOG. |

## 4. Build, test, run

Prerequisites:
- Windows 10 2004+ or Windows 11.
- .NET 10 SDK (`global.json` pins the feature band).
- Visual Studio 2022 17.14+ / Rider are optional.

```bash
dotnet restore
dotnet build -c Debug
dotnet test --solution Overpane.slnx
dotnet run --project src/Overpane.App
```

- CI (`.github/workflows/ci.yml`) runs restore → build (Release, warnings as errors) → test on `windows-latest`. **CI must stay green.**
- If you cannot run Windows-only code locally (for example, a cloud sandbox), say so explicitly. Rely on CI and pure `Overpane.Core` tests, and mark the manual acceptance tests as *not yet verified* in STATUS.md.

## 5. Code layout and rules

Read [`docs/architecture.md`](docs/architecture.md) for the full layout.

- **Reuse open source first** (owner's standing instruction). Before building a component that is more than a small job, research whether open-source code already does it well. If using it saves time without lowering quality, use it as a package, or adapt its source and build on it.
  - **Licenses:** permissive licenses (MIT, BSD, Apache-2.0) are fine; keep their notices. Ask the owner before using copyleft code or code with no clear license.
  - The clean-room rule (§1) still forbids anything from WindowTop.
  - Note what you evaluated and why you chose it in the WORKLOG, or in an ADR if the choice is hard to reverse.
- **Dependency rule:** `App → Platform → Core` (and `Rendering → Platform/Core`). `Core` has **no** Windows APIs and **no** WPF types. If logic can be pure, it goes in Core with unit tests.
- **Interop:** add APIs to `src/Overpane.Platform/NativeMethods.txt` (CsWin32). Don't hand-write `DllImport` unless CsWin32 can't express the API, and comment why if you do.
- **Foreign-window mutations go through `WindowMutator`** (journaled; ADR-0005). Calling `SetWindowPos`, `SetWindowLong(Ptr)`, `SetLayeredWindowAttributes`, `ShowWindow` and similar *directly* on another process's window is a bug.
- **Never block on foreign windows:** use `SendMessageTimeout` with `SMTO_ABORTIFHUNG` (≤ 100 ms) and async positioning flags.
- **DPI:** physical pixels across component boundaries. Convert to DIPs only in WPF views.
- **Settings defaults** live in one place: `src/Overpane.Core/Settings/`. Every default cites its requirement ID in a comment, and `SettingsDefaultsTests` asserts it. Changing a default means changing the spec, the code and the test together.
- **Reference requirement IDs** in code comments where behavior is non-obvious (`// PIP-021: keep hidden target restored so thumbnail stays live`), in test names, and in commit messages.
- Style: `.editorconfig` is authoritative. File-scoped namespaces, `var` when the type is obvious, `sealed` by default, no `#region`s, XML docs on public types in Core/Platform.
- Nullable is enabled and warnings are errors. Don't suppress a warning without a justification comment.

## 6. Git workflow

- Branch per unit of work: `feat/<id>-short-name`, `fix/…`, `spike/<SPIKE-id>`, `docs/…`.
- Conventional commits referencing IDs: `feat(pip): hidden-original via layered alpha (PIP-020, SPIKE-01)`.
- PRs use the template. Every PR states which docs were updated, or why none needed it.
- Don't push directly to `main` except for docs-only status updates, and only when the user has said that's fine.
- Never commit secrets, user data, or binaries other than small icons in `assets/`.

## 7. Definition of done (per requirement)

1. Code implements the requirement as written (or the spec is updated first with the user's agreement).
2. Unit tests for any pure logic. Manual acceptance steps from the spec are executed and noted in WORKLOG, or explicitly marked unverified.
3. No regressions in NFR-001 (never lose a window). Journal entries are created and cleared correctly.
4. Docs updated per §3. ROADMAP box ticked.
5. CI green.

## 8. Safety rules specific to this app

- Testing PiP/Glass can hide or make transparent real windows on the developer's machine. Always keep the watchdog enabled in Debug builds. Know the recovery: the tray **Exit**, or run `Overpane.exe --restore-all` (M1).
- Don't experiment on elevated system windows, or on apps holding unsaved user work, without asking.
- Spikes live in `spikes/` on spike branches and are never merged into `src/`.

## 9. Using subagents (owner's standing instruction)

- **Parallelize only when quality is unaffected.** Each subagent owns a disjoint set of files and works in its own worktree. The orchestrating agent reviews, merges and integrates the work, and verifies the real app itself.
- **Model choice:** use a cheaper model only for tasks it can do **just as well**, such as mechanical edits, searches, log or doc sweeps and read-only research. Anything that could affect the application's quality in any way gets the strongest model: architecture, Win32/DWM/GPU code, tests, UI, reviews and integration. When in doubt, choose quality.
- **Worktrees branch from `main`.** Tell each subagent to fast-forward to the feature commit first (see KNOWLEDGE.md). Only one normal-mode `Overpane.exe` can run at a time across all worktrees.
