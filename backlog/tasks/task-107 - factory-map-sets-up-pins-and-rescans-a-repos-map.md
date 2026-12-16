---
id: TASK-107
title: factory map sets up, pins and rescans a repo's map
status: To Do
assignee: []
created_date: '2026-12-16T21:29:43Z'
labels:
  - build
  - cli
  - groma-maps
dependencies:
  - TASK-106
documentation:
  - openspec/changes/groma-maps/specs/map/spec.md
priority: medium
ordinal: 125000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice 2 of change groma-maps. New command factory map [<repo>], ported to the C# CLI, reusing register's map setup: set up a missing map, set scanners to the lockfile's versions, rescan. With no repo, every registered repo whose checkout is found; name the rest.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Each map scenario has an end-to-end test with a stub groma
- [ ] #2 factory map is in the dispatcher's ported list and in factory help
- [ ] #3 user-guide.md documents factory map
<!-- AC:END -->
