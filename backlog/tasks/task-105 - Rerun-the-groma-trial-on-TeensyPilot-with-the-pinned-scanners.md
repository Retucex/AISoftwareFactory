---
id: TASK-105
title: Rerun the groma trial on TeensyPilot with the pinned scanners
status: Done
assignee: []
created_date: '2026-12-16T21:29:26Z'
updated_date: '2026-12-16T21:36:35Z'
labels:
  - design
dependencies: []
references:
  - TASK-6.4
documentation:
  - knowledge/research/org-architecture.md
  - knowledge/research/tool-hands-on-checks.md
priority: medium
ordinal: 123000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Fast lane: research for change groma-maps, no requirement changes. Add @groma/scanner-csharp and @groma/scanner-cpp at factory.lock.yml's versions to TeensyPilot's map (targets/teensypilot/groma through the .groma symlink) and scan. Record what a populated map looks like and settle the proposal's guesses. TeensyPilot is a factory test: no hardware checks.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Map scanned with both pinned scanners; element and relationship counts recorded in tool-hands-on-checks.md
- [x] #2 Whether groma view <id> --plain scans (writes into the map) is checked and recorded; if it does, a task is filed to fix links and view
- [x] #3 Whether and where a map records its last scan (commit or date) is recorded, settling the proposal's staleness guess
- [x] #4 conventions.md and org-architecture §6 say where the trial stands, and whether groma stays optional
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
TeensyPilot's map (personal-factory/targets/teensypilot/groma) now has @groma/scanner-csharp 0.2.3 and @groma/scanner-cpp 0.1.1 and was scanned: 31 elements (1 system, 30 components, one per source file), 0 relationships, 0 flows; the repo showed no change. The cpp scanner produced nothing until two X-macro files were excluded in config.json; scan still exits 0. The C# projects are pre-SDK and not analysed. groma view --plain writes nothing (no task needed); full-screen groma view scans. A map records no scan point (write-revision is a gitignored counter), so the staleness warning is dropped from the index spec and TASK-108. New finding: groma sometimes moves csharp 0.2.3 to 0.2.4 unasked, so register and map now re-pin after the scan (specs updated). Upstream ask filed as TASK-112. Recorded in tool-hands-on-checks.md, org-architecture §6 and conventions §8; groma stays optional.
<!-- SECTION:FINAL_SUMMARY:END -->
