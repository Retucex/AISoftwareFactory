---
id: TASK-106
title: Register sets up and scans the repo's groma map
status: Done
assignee: []
created_date: '2026-12-16T21:29:42Z'
updated_date: '2026-12-16T21:40:52Z'
labels:
  - build
  - cli
  - groma-maps
dependencies:
  - TASK-105
documentation:
  - openspec/changes/groma-maps/specs/register/spec.md
priority: medium
ordinal: 124000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice 1 of change groma-maps. factory register creates the map at every footprint (targets/<repo>/groma via the excluded .groma symlink at none, groma/ in the repo otherwise), adds the scanners groma scanner discover recommends at the lockfile's versions, and runs the first scan. Undo the AGENTS.md groma init writes at none. Without groma, skip and say so. Put the setup in a module factory map (next slice) reuses. Update workflow.md (register) and user-guide.md.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Each register scenario has an end-to-end test with a stub groma that records its calls
- [x] #2 At none, git status in the fixture repo is clean, including when it already tracks an AGENTS.md
- [x] #3 A scanner the lockfile does not pin is named and not added
- [x] #4 user-guide.md and workflow.md describe the map setup
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
New GromaMap module (Factory.Cli/GromaMap.cs) sets up a map (the .groma symlink at none, groma init --directory, AGENTS.md snapshot and restore at none), adds the scanners groma scanner discover --json recommends at the lockfile's versions (Lockfile gains Scanners), scans, passes on scanner errors with the exclude hint, and re-pins any scanner the scan moved (groma plugin list / plugin update). Register calls it at every footprint; without groma it says to run factory map <id>; an existing groma/ is kept. 8 end-to-end tests with a stub groma (none, unpinned scanner, tracked AGENTS.md, scanner error, drift, specs, existing map, groma missing). Checked once with real groma 0.8.0 on a scratch C# repo: 2 elements, csharp at 0.2.3, repo clean. user-guide.md and workflow.md describe it. 375 tests pass.
<!-- SECTION:FINAL_SUMMARY:END -->
