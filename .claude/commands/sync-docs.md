---
description: Detect and fix drift between the code and the living docs
---

Audit the repo for documentation drift, then fix it.

1. `docs/architecture.md`: does the solution layout, project list, process model and key flows match `src/`? Fix any statement that is no longer true.
2. `docs/ROADMAP.md`: for each `[x]` item, does the code exist? For each `[ ]` item, has it actually been implemented? Grep for the requirement IDs in `src/` and `tests/`.
3. `src/Overpane.Core/Settings`: every default must match the value stated in the specs. Run `dotnet test --project tests/Overpane.Core.Tests --filter-class "*SettingsDefaultsTests"`.
4. `docs/adr/README.md`: does the index match the files and their statuses?
5. `docs/agent/STATUS.md`: is it current with `git log`?
6. `AGENTS.md`: are the build commands still correct?

Report each mismatch found, then fix the docs. If the *code* is wrong relative to an accepted spec, list it as a bug instead of changing the spec. Commit as `docs: sync living docs with code`.
