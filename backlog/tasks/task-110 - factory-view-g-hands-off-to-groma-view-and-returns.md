---
id: TASK-110
title: 'factory view: g hands off to groma view and returns'
status: To Do
assignee: []
created_date: '2026-12-16T21:29:44Z'
labels:
  - build
  - cli
  - groma-maps
dependencies: []
documentation:
  - openspec/changes/groma-maps/specs/view/spec.md
priority: medium
ordinal: 128000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice 5 of change groma-maps. In factory view, g suspends the TUI and runs groma view full screen in the map's store: the selected groma element link as target, else the selected item's repo map, else the workspace's own. On exit, restore the view with its selection and reload. No map or no groma: say so in the status line. Hosting groma inside a panel is out of scope (needs a terminal emulator).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Command builder (store, target) has unit tests for each case in the view spec
- [ ] #2 Resume keeps selection and reloads; checked by hand once in a real terminal
- [ ] #3 No map and no groma show a status line message and change nothing
- [ ] #4 user-guide.md key table lists g
<!-- AC:END -->
