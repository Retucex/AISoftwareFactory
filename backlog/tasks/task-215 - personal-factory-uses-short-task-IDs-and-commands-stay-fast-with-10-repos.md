---
id: TASK-215
title: personal-factory uses short task IDs, and commands stay fast with 10 repos
status: In Progress
assignee: []
created_date: '2026-12-24T03:36:53Z'
updated_date: '2026-12-24T04:00:08Z'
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
- [ ] #1 The time of factory next, index and view in a workspace of 10 repos, before and after, is in the task's notes
- [ ] #2 In personal-factory the workspace's prefix is task, and TeensyPilot's first new task has its short
<!-- AC:END -->
