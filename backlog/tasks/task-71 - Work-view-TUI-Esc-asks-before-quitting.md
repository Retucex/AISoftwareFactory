---
id: TASK-71
title: 'Work view TUI: Esc asks before quitting'
status: Done
assignee: []
created_date: '2026-12-15T20:54:58Z'
updated_date: '2026-12-15T20:56:58Z'
labels:
  - build
  - cli
dependencies:
  - TASK-60
references:
  - tools/factory/Factory.Cli/Tui/ViewApp.cs
priority: low
ordinal: 79000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Esc quits factory view at once. It should open a small confirm popup: Enter, Esc or y quits; any other key closes the popup and stays. Asked 2026-12-15.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Esc outside the filter line opens a quit confirmation
- [x] #2 In it, Enter, Esc or y quits; any other key closes it
- [x] #3 Esc in the filter line still clears the filter
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
ViewApp.ConfirmQuit runs a small Dialog; OnKey answers it first (Enter/Esc/y quit, any other key closes). Filter Esc handled before it. Checked in tmux.
<!-- SECTION:NOTES:END -->
