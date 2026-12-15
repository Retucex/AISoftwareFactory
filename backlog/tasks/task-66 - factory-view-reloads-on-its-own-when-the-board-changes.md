---
id: TASK-66
title: factory view reloads on its own when the board changes
status: To Do
assignee: []
created_date: '2026-12-15T03:00:06Z'
labels:
  - build
dependencies: []
references:
  - knowledge/research/parallel-sessions-worktrees.md
priority: low
ordinal: 74000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Per decision-12. Today the view reloads only on r. Reload when board files change in any location the view reads, without heavy polling.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 An edit made from another session shows up without pressing r
- [ ] #2 Idle cost stays low (no busy polling of git)
<!-- AC:END -->
