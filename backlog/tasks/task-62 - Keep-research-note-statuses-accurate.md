---
id: TASK-62
title: Keep research note statuses accurate
status: To Do
assignee: []
created_date: '2026-12-15T02:30:27Z'
updated_date: '2026-12-15T02:30:31Z'
labels:
  - docs
  - build
  - cli
dependencies: []
references:
  - docs/conventions.md
  - knowledge/research
priority: medium
ordinal: 70000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Research note statuses (draft, stable, deprecated) drift: nothing prompts a change after the template sets draft. 10 of 12 notes are draft, including ones decisions rely on.

Owner's choices (2026-12-14):
- Mismatches only warn, never fail --check.
- A note is stable when every decision that cites it is accepted (a note can back many decisions).
- Add a superseded_by key for deprecated notes. A deprecated note with it empty means the replacement research is not done yet.

> [!question] Guess
> Notes linked only from tasks (no decisions): stable when all those tasks are Done. Confirm or drop.

Plan, in order:
1. Write the lifecycle rule in conventions §4 and register superseded_by (research, relative path) in the key registry and Registry.cs.
2. Add the status step to the skills and workflow steps that record decisions, close tasks and write research (cited notes go stable when all their decisions are accepted; a replaced note goes deprecated with superseded_by).
3. factory index --check warns: draft notes whose citing decisions are all accepted; notes past stale_after; missing stale_after; deprecated with empty superseded_by (replacement pending).
4. factory index derives links by scanning decision and task bodies for links into knowledge/research/, plus the note's own tasks key. No second copy of links.
5. factory next shows a one-line summary of those warnings.
Then apply the rule once to the current notes.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Conventions §4 defines when a research note is draft, stable or deprecated, and registers superseded_by
- [ ] #2 Decision, task-closing and research skills or workflow steps include the status update
- [ ] #3 factory index --check warns (exit code unchanged) on status mismatches, past stale_after, missing stale_after and deprecated notes with empty superseded_by
- [ ] #4 Links come from scanning decision and task bodies, with tests
- [ ] #5 factory next shows the warning summary
- [ ] #6 Current research notes have correct statuses and stale_after
- [ ] #7 docs/user-guide.md describes the warnings
<!-- AC:END -->
