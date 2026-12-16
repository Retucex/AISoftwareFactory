---
id: TASK-83
title: Hook OpenSpec into the process, and use it for the toolkit itself
status: In Progress
assignee: []
created_date: '2026-12-15T22:51:03Z'
updated_date: '2026-12-16T16:29:34Z'
labels:
  - build
dependencies: []
priority: high
ordinal: 91000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
OpenSpec is meant to be the living record of requirements (workflow.md §2), but it is only loosely hooked in. The toolkit has never had an OpenSpec change: openspec/specs/ is empty and every feature went through Backlog.md tasks alone, so the toolkit skips the process it asks products to follow. Nothing checks that a requirement-changing task has a change (the fast-lane test), that a change validates (openspec validate), or that a change whose slices are done gets archived. Check each step of workflow.md §2 for where OpenSpec is read or written, close the gaps in the CLI, the session hook and the skills, and backfill the toolkit's own living specs. See knowledge/research/holistic-gap-review.md §7.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Specs exist in openspec/specs/ for the toolkit's shipped capabilities (install and doctor, init and register, refresh, index, next, tasks-md, links and view), and the next requirement-changing toolkit work goes through an OpenSpec change
- [ ] #2 factory index (or doctor) runs openspec validate on each store and reports changes whose slices are all done but not archived
- [ ] #3 A task that changes a requirement without naming a change is flagged, where the fast-lane test can be read (a label, or a check in /implement or code-review)
- [ ] #4 workflow.md §2 names, for each step, the OpenSpec command or file it reads or writes
<!-- AC:END -->
