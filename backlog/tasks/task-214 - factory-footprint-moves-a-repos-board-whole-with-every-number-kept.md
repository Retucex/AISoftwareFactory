---
id: TASK-214
title: factory footprint moves a repo's board whole, with every number kept
status: To Do
assignee: []
created_date: '2026-12-24T03:36:52Z'
labels:
  - ready-for-agent
  - build
  - short-task-ids
dependencies:
  - TASK-212
references:
  - groma:boardin
documentation:
  - openspec/changes/short-task-ids/specs/footprint-move/spec.md
priority: high
ordinal: 232000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change short-task-ids. A move to or from full recreates open tasks and decisions under new numbers, since they came from a shared board. With a board per repo the folder moves as openspec/ does.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 End-to-end tests cover the scenarios of the footprint-move delta
- [ ] #2 A test moves a repo none to full to none and finds every task and decision, finished ones included, with the same IDs
- [ ] #3 The code that recreates and renumbers items is gone
- [ ] #4 docs/user-guide.md §3, workflow §8 and conventions §5.2 describe the move
<!-- AC:END -->
