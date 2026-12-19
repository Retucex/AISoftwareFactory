---
id: TASK-130
title: Remap the toolkit so Work/WorkGraph.cs and Work/WorkLoader.cs are on the map
status: Done
assignee: []
created_date: '2026-12-17T22:24:54Z'
updated_date: '2026-12-19T17:42:32Z'
labels:
  - build
dependencies: []
references:
  - knowledge/retros/2026-12-17-notices-session.md
priority: medium
ordinal: 148000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Fast lane: both files exist but groma view factory lists no element for them, though specs name groma:workgraph and groma:workloader. Retrospective: knowledge/retros/2026-12-17-notices-session.md.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 tools/factory/factory map . puts both files on the map, or the cause of their absence is found and fixed
- [x] #2 TASK-124 references groma:workgraph and groma:workloader
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Already on the map: both elements have been in groma/ since TASK-113 (03b0ecb, 2026-12-17). On 2026-12-19 factory map . created nothing and changed no file, groma view lists workgraph and workloader, and TASK-124 references both. No code change.
<!-- SECTION:FINAL_SUMMARY:END -->
