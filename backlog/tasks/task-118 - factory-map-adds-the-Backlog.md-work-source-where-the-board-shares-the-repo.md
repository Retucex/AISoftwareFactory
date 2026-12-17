---
id: TASK-118
title: factory map adds the Backlog.md work source where the board shares the repo
status: To Do
assignee: []
created_date: '2026-12-17T21:18:51Z'
updated_date: '2026-12-17T21:23:07Z'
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
- [ ] #1 factory map and register add the backlog work source (groma plugin add backlog) when they set up the workspace's own map or a repo map at footprint full
- [ ] #2 maps of repos at none or specs get no work source
- [ ] #3 a refresh never adds or removes a work source
- [ ] #4 factory index warns (never fails --check) when the workspace map or a map at full lists no work source, naming groma plugin add backlog
- [ ] #5 end-to-end tests with the stub groma cover each footprint, the workspace map and the index warning
<!-- AC:END -->
