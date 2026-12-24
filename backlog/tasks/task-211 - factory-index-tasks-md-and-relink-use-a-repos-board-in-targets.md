---
id: TASK-211
title: factory index, tasks-md and relink use a repo's board in targets/
status: In Progress
assignee: []
created_date: '2026-12-24T03:36:51Z'
updated_date: '2026-12-24T03:43:43Z'
labels:
  - ready-for-agent
  - build
  - short-task-ids
dependencies:
  - TASK-209
documentation:
  - openspec/changes/short-task-ids/specs/index/spec.md
  - openspec/changes/short-task-ids/specs/item-ownership/spec.md
priority: high
ordinal: 229000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change short-task-ids. A change of a repo at none has its slices on the repo's board, so tasks.md and the documentation links must come from there, and index must check that board as it checks the workspace's.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Tests cover the scenarios of the index delta and item-ownership's Repo at none
- [ ] #2 tasks-md and relink for a change in targets/<repo>/ use that repo's board, and the workspace's board too while it holds tasks labelled with the change
- [ ] #3 docs/workflow.md §4 and conventions §5 say which board holds a task
<!-- AC:END -->
