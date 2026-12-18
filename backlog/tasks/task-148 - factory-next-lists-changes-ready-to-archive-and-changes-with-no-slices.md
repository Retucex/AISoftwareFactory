---
id: TASK-148
title: factory next lists changes ready to archive and changes with no slices
status: To Do
assignee: []
created_date: '2026-12-18T03:35:17Z'
labels:
  - next-archive-ready
  - build
  - cli
dependencies: []
priority: medium
ordinal: 166000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change next-archive-ready (openspec/changes/next-archive-ready/). Fast lane does not apply: it adds requirements to the next spec.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 next lists active changes whose slices are all Done, using index's finished-change rule, naming openspec archive
- [ ] #2 next lists active changes with no labelled task
- [ ] #3 end-to-end tests cover both sections and an open slice
- [ ] #4 factory tasks-md next-archive-ready run and factory index passes
<!-- AC:END -->
