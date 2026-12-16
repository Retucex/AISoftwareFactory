---
id: TASK-83
title: Hook OpenSpec into the process, and use it for the toolkit itself
status: Done
assignee: []
created_date: '2026-12-15T22:51:03Z'
updated_date: '2026-12-16T16:36:28Z'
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
- [x] #1 Specs exist in openspec/specs/ for the toolkit's shipped capabilities (install and doctor, init and register, refresh, index, next, tasks-md, links and view), and the next requirement-changing toolkit work goes through an OpenSpec change
- [x] #2 factory index (or doctor) runs openspec validate on each store and reports changes whose slices are all done but not archived
- [x] #3 A task that changes a requirement without naming a change is flagged, where the fast-lane test can be read (a label, or a check in /implement or code-review)
- [x] #4 workflow.md §2 names, for each step, the OpenSpec command or file it reads or writes
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Ten living specs backfilled (83.1). The openspec-checks change (83.2) went through the full flow and is archived: factory index validates each store, failing under --check (83.4), and warns on changes whose slices are all Done (83.5); the workspace CLAUDE.md template, the tracker doc and the toolkit CLAUDE.md apply the fast-lane test before building (83.6); workflow.md §2 names OpenSpec's part in each step (83.3). Not run: an agent bench run of fast-lane-fix on the new text (costs money).
<!-- SECTION:FINAL_SUMMARY:END -->
