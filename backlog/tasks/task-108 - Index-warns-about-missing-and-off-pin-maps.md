---
id: TASK-108
title: Index warns about missing and off-pin maps
status: To Do
assignee: []
created_date: '2026-12-16T21:29:43Z'
updated_date: '2026-12-16T21:36:27Z'
labels:
  - build
  - cli
  - groma-maps
dependencies:
  - TASK-105
  - TASK-107
documentation:
  - openspec/changes/groma-maps/specs/index/spec.md
priority: medium
ordinal: 126000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice 3 of change groma-maps. For each registered repo whose map it can read, factory index warns (never fails, even with --check) about no map and a scanner off the lockfile's version. Each warning names factory map <repo>. TASK-105 found a map records no scan point, so the staleness warning is dropped from the spec.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Each index scenario has a test on fixture maps
- [ ] #2 index --check passes with only map warnings
- [ ] #3 user-guide.md lists the map warnings
<!-- AC:END -->
