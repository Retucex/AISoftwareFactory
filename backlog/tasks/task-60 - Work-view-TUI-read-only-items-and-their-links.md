---
id: TASK-60
title: 'Work view TUI, read-only: items and their links'
status: To Do
assignee: []
created_date: '2026-12-14T20:25:04Z'
labels:
  - build
  - cli
  - ready-for-agent
dependencies:
  - TASK-56
  - TASK-57
references:
  - knowledge/research/unified-work-view.md
priority: high
ordinal: 68000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
First cut of the decision-11 TUI on Terminal.Gui, a front end over factory links --json. Lists tasks, decisions, changes and specs; a detail pane shows the selected item's links, and following a link selects that item. No updates yet.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Lists tasks (filterable by status and label), decisions, changes and specs of the current workspace
- [ ] #2 Detail pane shows the selected item's neighbours from factory links; Enter on one jumps to it
- [ ] #3 Reads only through factory links and the tools' JSON commands
- [ ] #4 Owner has used it on this toolkit's board and on personal-factory; findings filed as tasks
- [ ] #5 docs/user-guide.md updated
<!-- AC:END -->
