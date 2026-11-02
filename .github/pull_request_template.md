## What

<!-- One or two sentences. -->

## Requirements

<!-- Spec IDs implemented/changed, e.g. AOT-010, AOT-011. Spikes: SPIKE-0N. -->

## Verification

- [ ] `dotnet build -c Release` (warnings as errors) and `dotnet test` pass
- [ ] Manual acceptance steps run on Windows 11: <!-- list, or "n/a" -->
- [ ] Manual acceptance steps run on Windows 10: <!-- list, or "not verified" -->
- [ ] NFR-001: no foreign-window mutation bypasses `WindowMutator`/journal

## Living docs (AGENTS.md §3)

- [ ] `docs/ROADMAP.md` checkboxes updated
- [ ] Spec updated (if behavior changed or was clarified)
- [ ] `docs/agent/KNOWLEDGE.md` (new platform facts)
- [ ] ADR / `docs/architecture.md` (if structure changed)
- [ ] `docs/agent/STATUS.md` + `WORKLOG.md` (session handoff)
