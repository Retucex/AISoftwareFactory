---
id: TASK-83.5
title: factory index reports finished changes not yet archived
status: To Do
assignee: []
created_date: '2026-12-16T16:32:29Z'
labels:
  - build
  - cli
  - openspec-checks
dependencies:
  - TASK-83.2
documentation:
  - openspec/changes/openspec-checks/proposal.md
parent_task_id: TASK-83
priority: high
ordinal: 99000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Spec: index, requirement 'Finished changes reported'. An active change with at least one slice task, all Done: warn that it is ready to archive and name factory tasks-md <change> and openspec archive <change>. Never fails, even under --check.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 A change whose slices are all Done is reported with both commands
- [ ] #2 A change with an open slice, or with no slice, is not reported
- [ ] #3 --check still passes on it
<!-- AC:END -->
