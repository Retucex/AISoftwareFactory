---
id: TASK-108
title: Index warns about missing and off-pin maps
status: Done
assignee: []
created_date: '2026-12-16T21:29:43Z'
updated_date: '2026-12-16T21:45:26Z'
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
- [x] #1 Each index scenario has a test on fixture maps
- [x] #2 index --check passes with only map warnings
- [x] #3 user-guide.md lists the map warnings
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
New MapHealth (Factory.Cli/MapHealth.cs), run by factory index after the research warnings: for each registered repo whose map it can read (at none in targets/<id>/, skipped when that folder is missing; at specs/full only with a recorded checkout) it warns 'no groma map' and 'map scanner <id> is <source>, not the lockfile's <pin>', each naming factory map <repo>; never a --check failure. Scanners are read with groma plugin list run in the map's folder (no checkout needed at none); without groma only the missing-map check runs. Staleness dropped per TASK-105. Repo docs and checkout lookup moved to Repos (shared with map). 4 tests in MapTests on fixture maps (healthy, no map, off pin with --check, specs repo not checked out); 386 pass. user-guide.md lists the warnings.
<!-- SECTION:FINAL_SUMMARY:END -->
