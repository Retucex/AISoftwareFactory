---
id: TASK-118
title: factory map adds the Backlog.md work source where the board shares the repo
status: To Do
assignee: []
created_date: '2026-12-17T21:18:51Z'
labels:
  - build
  - map-work-source
dependencies: []
documentation:
  - openspec/specs/map/spec.md
priority: medium
ordinal: 136000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change map-work-source. groma init leaves workSources empty and factory map adds only scanners, so no map it sets up shows tasks (found 2026-12-17; fixed by hand in this repo, af8f2e7).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 factory map adds the backlog work source (groma plugin add backlog) when it sets up the workspace's own map or a repo map at footprint full,factory map at none or specs adds no work source,refresh adds a missing work source to an existing map at footprint full or the workspace and says so,end-to-end tests with the stub groma cover each footprint and the workspace
<!-- AC:END -->
