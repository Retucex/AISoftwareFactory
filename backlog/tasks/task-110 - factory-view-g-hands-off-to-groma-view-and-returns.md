---
id: TASK-110
title: 'factory view: g hands off to groma view and returns'
status: Done
assignee: []
created_date: '2026-12-16T21:29:44Z'
updated_date: '2026-12-16T22:32:03Z'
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
- [x] #1 Command builder (store, target) has unit tests for each case in the view spec
- [x] #2 Resume keeps selection and reloads; checked by hand once in a real terminal
- [x] #3 No map and no groma show a status line message and change nothing
- [x] #4 user-guide.md key table lists g
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
g in factory view: ViewApp.Run returns a hand-off request (map folder, selected link) and stops; ViewCommand runs groma view on the terminal (Machine.RunAttached), then reloads the model and starts a new ViewApp with the link re-selected. GromaHandOff (no Terminal.Gui) picks the folder: the selected element link or item's repo map, else the selected item's repo, else the workspace's own; MapFolder looks in targets/<repo>/ then the recorded checkout. No target is passed: groma view <id> prints Markdown and exits, so the spec and proposal now say the map opens whole. In targets/<repo>/ groma shows the saved map without scanning ('No source project detected'), checked on a copy: 31 elements kept. 8 unit tests (GromaHandOffTests); 400 pass. Checked in a real terminal through tmux on personal-factory: g on a change's second link opened groma's TeensyPilot map (31 elements), Ctrl+C came back on the same change with the same link highlighted; g on a workspace task said the workspace has no map. user-guide key table lists g.
<!-- SECTION:FINAL_SUMMARY:END -->
