---
id: TASK-118
title: factory map adds the Backlog.md work source where the board shares the repo
status: Done
assignee: []
created_date: '2026-12-17T21:18:51Z'
updated_date: '2026-12-19T06:21:39Z'
labels:
  - build
  - map-work-source
dependencies: []
documentation:
  - openspec/specs/map/spec.md
modified_files:
  - tools/factory/Factory.Cli/GromaMap.cs
  - tools/factory/Factory.Cli/MapHealth.cs
  - tools/factory/Factory.Cli/Machine.cs
  - tools/factory/Factory.Cli/Commands/MapCommand.cs
  - tools/factory/Factory.Cli/Commands/RegisterCommand.cs
  - tools/factory/Factory.Tests/MapTests.cs
  - tools/factory/Factory.Tests/RepoTestBase.cs
  - openspec/changes/map-work-source/specs/map/spec.md
priority: medium
ordinal: 136000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change map-work-source. groma init leaves workSources empty and factory map adds only scanners, so no map it sets up shows tasks (found 2026-12-17; fixed by hand in this repo, af8f2e7).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 factory map and register add the backlog work source (groma plugin add backlog) when they set up the workspace's own map or a repo map at footprint full
- [x] #2 maps of repos at none or specs get no work source
- [x] #3 a refresh never adds or removes a work source
- [x] #4 factory index warns (never fails --check) when the workspace map or a map at full lists no work source, naming groma plugin add backlog
- [x] #5 end-to-end tests with the stub groma cover each footprint, the workspace map and the index warning
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
factory map and register add groma's backlog work source when they set up the workspace's own map or one at full, never on refresh; factory index warns when it is missing. groma now runs with the release's bin first on PATH: without a backlog there it tries npm install --global backlog.md@latest (found checking against real groma).
<!-- SECTION:FINAL_SUMMARY:END -->
