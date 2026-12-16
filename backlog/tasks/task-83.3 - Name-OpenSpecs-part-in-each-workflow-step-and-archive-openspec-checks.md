---
id: TASK-83.3
title: Name OpenSpec's part in each workflow step, and archive openspec-checks
status: To Do
assignee: []
created_date: '2026-12-16T16:30:24Z'
updated_date: '2026-12-16T16:32:32Z'
labels:
  - build
  - docs
dependencies:
  - TASK-83.2
  - TASK-83.4
  - TASK-83.5
  - TASK-83.6
parent_task_id: TASK-83
priority: high
ordinal: 97000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
workflow.md §2 names, for each step, the OpenSpec command or file it reads or writes; user-guide.md follows. Once the openspec-checks slices are Done, run factory tasks-md and openspec archive openspec-checks, so its deltas merge into the living specs.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 workflow.md §2 names the OpenSpec command or file for each step
- [ ] #2 openspec-checks is archived and factory index --check passes
<!-- AC:END -->
