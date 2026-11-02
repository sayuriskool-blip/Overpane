---
description: Implement one or more spec requirements end-to-end (e.g. /implement AOT-010 AOT-011)
argument-hint: <REQ-ID> [REQ-ID...]
---

Implement these requirements: **$ARGUMENTS**

1. **Load context.**
   - Find each ID in `docs/spec/*.md` and read the full row plus its section.
   - Grep `docs/agent/KNOWLEDGE.md`, `docs/research/spikes.md` and `docs/adr/` for the ID and its area.
   - If a spike that blocks this ID is still `open`, stop and propose running `/spike` first.
2. **Plan.** List the files you will touch and the tests you will add. Identify what can be pure logic in `Overpane.Core` and test it first.
3. **Implement** following AGENTS.md §5:
   - change foreign windows only through `WindowMutator`;
   - add interop through `NativeMethods.txt`;
   - put settings defaults in `Overpane.Core/Settings` with an ID comment;
   - work in physical pixels.
4. **Verify.**
   - Run `dotnet build Overpane.slnx -c Release` (warnings are errors) and `dotnet test --solution Overpane.slnx`.
   - Run the relevant manual acceptance steps from the spec if you can drive Windows. Otherwise list them as *not verified*.
5. **Update docs in the same change:**
   - ROADMAP checkbox;
   - the spec, if behavior was clarified;
   - KNOWLEDGE, for any platform fact you learned;
   - architecture/ADR, if structure changed.
6. **Commit** with a conventional message that cites the IDs, e.g. `feat(aot): highlight border tracking (AOT-014)`.
7. Summarize what was done, what was verified, and what remains.
