---
id: TASK-210
title: factory view and factory links show a repo's board in targets/
status: In Progress
assignee: []
created_date: '2026-12-24T03:36:50Z'
updated_date: '2026-12-24T03:40:24Z'
labels:
  - ready-for-agent
  - build
  - short-task-ids
dependencies:
  - TASK-209
documentation:
  - openspec/changes/short-task-ids/specs/view/spec.md
  - openspec/changes/short-task-ids/specs/links/spec.md
  - openspec/changes/short-task-ids/specs/item-ownership/spec.md
priority: high
ordinal: 228000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change short-task-ids. The view lists only the boards of repos at full beside the workspace's, so tasks on a board in targets/ would be invisible there, and links would say the ID does not exist.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Tests cover the scenarios of the view and links deltas, with targets/<repo>/backlog/ made by hand
- [ ] #2 An edit in the view of a task on such a board runs backlog in targets/<repo>/
- [ ] #3 docs/user-guide.md's tables of boards read are right for every footprint
<!-- AC:END -->
