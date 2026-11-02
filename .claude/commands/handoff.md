---
description: End-of-session handoff — update STATUS, WORKLOG, ROADMAP, KNOWLEDGE
---

Close out this session so the next agent (or human) can continue with zero context.

1. Run `git status` and `git log --oneline` since the session started, and review what changed.
2. **Overwrite** `docs/agent/STATUS.md`:
   - last-updated date and milestone;
   - **Now**: the true state of the code;
   - **Next**: an ordered list of concrete requirement IDs or spikes;
   - **Blockers / questions for the user**;
   - **Verification state**: what was and wasn't verified on real Windows.
   - Keep it under ~60 lines.
3. **Prepend** an entry to `docs/agent/WORKLOG.md` using its template: done, decisions, IDs touched, verified / not verified, follow-ups. Do not edit older entries.
4. Tick or flag boxes in `docs/ROADMAP.md` for the work done.
5. Add any newly learned platform facts to `docs/agent/KNOWLEDGE.md`, with evidence.
6. If conventions changed or a recurring mistake happened, make a surgical edit to `AGENTS.md`.
7. Commit the docs: `docs: session handoff YYYY-MM-DD`. Push only if the user has asked you to push in this session.
8. Print a 5-line summary for the user.
