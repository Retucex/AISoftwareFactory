---
id: TASK-215
title: personal-factory uses short task IDs, and commands stay fast with 10 repos
status: In Progress
assignee: []
created_date: '2026-12-24T03:36:53Z'
updated_date: '2026-12-24T04:02:41Z'
labels:
  - ready-for-agent
  - build
  - short-task-ids
dependencies:
  - TASK-213
  - TASK-214
documentation:
  - openspec/changes/short-task-ids/specs/task-ids/spec.md
priority: high
ordinal: 233000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change short-task-ids. First real use, after a release. next and index read one more board per repo, and nobody has measured what that costs in a workspace of many repos.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The time of factory next, index and view in a workspace of 10 repos, before and after, is in the task's notes
- [ ] #2 In personal-factory the workspace's prefix is task, and TeensyPilot's first new task has its short
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Speed, 10 repos at none with 200 tasks (80 open), 9 runs each in turn, medians on the owner's Linux machine under light load: factory next --all 11 ms on 0.8.0 (one board) and 11 ms on the new build (11 boards); index --check 529 and 918 ms; view until its first list 369 and 653 ms. next reads the task files itself; index and view start backlog once per board.
<!-- SECTION:NOTES:END -->
