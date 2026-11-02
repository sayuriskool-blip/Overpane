# CLAUDE.md

@AGENTS.md

## Claude Code specifics

Project slash commands live in `.claude/commands/`:

| Command | Use it |
|---|---|
| `/session-start` | At the start of every session. Reads STATUS, WORKLOG and the relevant specs, then proposes the next step. |
| `/implement <ID>` | To implement one requirement (e.g. `/implement AOT-010`). Loads the spec row, KNOWLEDGE and ADRs, then walks the definition of done (AGENTS.md §7). |
| `/spike <SPIKE-ID>` | To run a platform experiment on a throwaway branch and record the outcome properly. |
| `/sync-docs` | To find and fix drift between code and specs/architecture/roadmap. |
| `/handoff` | At the end of every session that changed anything. Overwrites STATUS, prepends WORKLOG, ticks ROADMAP, and adds KNOWLEDGE entries. |

- Keep this file short. Rules every agent needs belong in `AGENTS.md`.
- Use the Windows-native tooling (`dotnet`, `gh`). Docs use forward-slash paths.
