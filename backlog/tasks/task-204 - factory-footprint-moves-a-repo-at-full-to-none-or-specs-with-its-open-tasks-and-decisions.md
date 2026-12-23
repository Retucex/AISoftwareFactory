---
id: TASK-204
title: >-
  factory footprint moves a repo at full to none or specs, with its open tasks
  and decisions
status: In Progress
assignee: []
created_date: '2026-12-23T04:56:31Z'
updated_date: '2026-12-23T05:25:07Z'
labels:
  - ready-for-agent
  - build
  - move-footprint
dependencies:
  - TASK-203
references:
  - groma:repos
  - groma:elsewhere
documentation:
  - openspec/changes/move-footprint/specs/footprint-move/spec.md
  - openspec/changes/move-footprint/proposal.md
priority: medium
ordinal: 222000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change move-footprint. At full the board is in the repo, and Backlog.md cannot move a task to another board. Open tasks and all decisions are recreated on the workspace board through its commands and get new numbers; finished tasks stay in git history. Copying the files was ruled out, because conventions §5.2 allows no write to a tool file. The two boards can use the same numbers, so only mentions that mean the moved item may be updated.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 End-to-end tests cover each scenario of Move to another footprint for a repo leaving full, and those of Open tasks recreated, Decisions recreated and Old numbers updated that go to the workspace
- [ ] #2 A test compares an open task with notes, comments, a checked criterion, a dependency and a documentation path before and after the move
- [ ] #3 After the move, factory index --check passes and factory next in the repo lists the moved tasks
- [ ] #4 docs/user-guide.md §3 says what happens to finished tasks and how to find them again
<!-- AC:END -->
