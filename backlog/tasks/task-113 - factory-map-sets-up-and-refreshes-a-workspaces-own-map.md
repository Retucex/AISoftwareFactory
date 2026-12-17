---
id: TASK-113
title: factory map sets up and refreshes a workspace's own map
status: To Do
assignee: []
created_date: '2026-12-17T00:10:47Z'
labels:
  - build
  - cli
  - groma-maps
dependencies: []
documentation:
  - openspec/changes/groma-maps/specs/map/spec.md
priority: low
ordinal: 131000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice 6 of change groma-maps (decision-16). factory map with the workspace's root as its path sets up groma/ at the root when groma scanner discover recommends a scanner, with the pinned scanners, the automaticUpdates write and a first scan, and removes or restores the AGENTS.md groma init writes; with no scanner recommended it says the workspace has no code groma can scan and writes nothing. factory map with no repo also rescans the workspace's map when it has one. Index checks the workspace's map pins only when it exists. Then map this toolkit.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 factory map . at a workspace root sets up groma/ with pinned scanners and automaticUpdates false; end-to-end test with the groma stub
- [ ] #2 No scanner recommended: says so, exits zero, writes nothing; tested
- [ ] #3 factory map with no repo rescans the workspace's map when it exists; tested
- [ ] #4 Index warns about an off-pin scanner in the workspace's map, and says nothing when there is no map; tested
- [ ] #5 templates/workspace/CLAUDE.md rule 14 and docs/user-guide.md cover the workspace's map
- [ ] #6 This toolkit's map set up with real groma and committed
<!-- AC:END -->
