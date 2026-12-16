---
id: TASK-107
title: factory map sets up, pins and rescans a repo's map
status: Done
assignee: []
created_date: '2026-12-16T21:29:43Z'
updated_date: '2026-12-16T21:43:56Z'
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
- [x] #1 Each map scenario has an end-to-end test with a stub groma
- [x] #2 factory map is in the dispatcher's ported list and in factory help
- [x] #3 user-guide.md documents factory map
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
New MapCommand (factory map [--workspace DIR] [<repo>]) reuses GromaMap: sets up a missing map, pins scanners, scans, sets back drifted ones; exits non-zero without groma or when a scan fails. A repo doc holds no local path, so register now records each checkout in ~/.config/factory/checkouts (Machine.CheckoutsFile), and factory map <path> finds the workspace by origin and records it; with no repo it maps every recorded checkout and names the rest. Spec gains 'Repo found by name or checkout'; proposal says why. In the dispatcher's ported list and help. 7 end-to-end tests (MapTests) on a shared RepoTestBase extracted from RegisterTests; 382 tests pass. Real run on TeensyPilot: factory map . recorded the checkout and set csharp back from a drifted 0.2.4 to 0.2.3. user-guide.md documents it.
<!-- SECTION:FINAL_SUMMARY:END -->
