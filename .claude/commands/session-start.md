---
description: Orient at the start of a session (status, recent work, next step)
---

You are starting a work session on Overpane. Orient yourself before changing anything:

1. Read `docs/agent/STATUS.md` in full.
2. Read the three most recent entries of `docs/agent/WORKLOG.md`.
3. Run `git status`, `git log --oneline -10`, and `gh run list --limit 3` to see the local state and recent CI.
4. For the first item under "Next" in STATUS.md, open the spec sections for its requirement IDs, and any spike, ADR or KNOWLEDGE entries it depends on.
5. Report back in under 15 lines:
   - current milestone and CI state;
   - what you propose to do in this session, as concrete requirement IDs;
   - anything blocking or ambiguous that needs the user's decision.

Do not start editing until the user confirms, unless they already told you what to do: $ARGUMENTS
