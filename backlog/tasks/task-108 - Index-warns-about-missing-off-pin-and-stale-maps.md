---
id: TASK-108
title: Index warns about missing, off-pin and stale maps
status: To Do
assignee: []
created_date: '2026-12-16T21:29:43Z'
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
Slice 3 of change groma-maps. For each registered repo whose map it can read, factory index warns (never fails, even with --check) about no map, a scanner off the lockfile's version, and a map scanned before the repo's last commit. Each warning names factory map <repo>. The staleness check uses what TASK-105 found; drop it from the spec if a map records no scan point.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Each index scenario has a test on fixture maps
- [ ] #2 index --check passes with only map warnings
- [ ] #3 user-guide.md lists the map warnings
<!-- AC:END -->
