---
description: Run a time-boxed technical spike from docs/research/spikes.md and record the result
argument-hint: <SPIKE-ID>
---

Run spike **$ARGUMENTS**.

1. Read its entry in `docs/research/spikes.md`: the questions, the candidates, the test matrix and the measures. Set its status to `in progress`.
2. Create the branch `spike/$ARGUMENTS` and a minimal console or WPF program under `spikes/$ARGUMENTS/`. The program is throwaway: optimize for learning speed, not code quality. It must still restore any window it modifies before exiting, including on Ctrl+C.
3. Run the matrix. Record **evidence** for every candidate: measured numbers, observed behavior per app, and any screenshots you saved.
4. Write the outcome:
   - in `docs/research/spikes.md`: status `resolved: <one-line answer>`, plus a short results table;
   - in `docs/agent/KNOWLEDGE.md`: the durable facts, with evidence;
   - in the affected ADR: create or update it (Proposed → Accepted, or a superseding ADR) if the result decides the architecture;
   - in the affected spec: tighten the requirement wording if needed.
5. Commit only the **docs** to a `docs/spike-$ARGUMENTS` branch or PR. Leave the spike code on its spike branch and do not merge it into `main`.
