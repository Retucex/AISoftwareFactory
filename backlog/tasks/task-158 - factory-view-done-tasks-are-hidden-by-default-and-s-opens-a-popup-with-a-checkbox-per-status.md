---
id: TASK-158
title: >-
  factory view: done tasks are hidden by default, and s opens a popup with a
  checkbox per status
status: Done
assignee: []
created_date: '2026-12-19T16:07:16Z'
updated_date: '2026-12-19T16:25:11Z'
labels:
  - view-status-popup
  - build
  - cli
dependencies: []
references:
  - groma:viewapp
  - groma:viewmodel
documentation:
  - openspec/specs/view/spec.md
  - openspec/changes/archive/2026-12-19-view-status-popup/specs/view/spec.md
modified_files:
  - tools/factory/Factory.Cli/Tui/ViewApp.cs
  - tools/factory/Factory.Cli/Tui/ViewModel.cs
  - tools/factory/Factory.Tests/ViewAppTests.cs
  - tools/factory/Factory.Tests/ViewModelTests.cs
  - docs/user-guide.md
priority: medium
ordinal: 176000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Most tasks on a board that has been used for a while are Done, so the list of open work in factory view is buried among finished tasks. The status filter (`s` / `S`) cannot help in one step: it shows any status or exactly one, so "everything but Done" needs `-status:done` typed in the filter each time the view starts. The owner asked on 2026-12-19 for done tasks to be hidden by default, and for `s` to open a popup with a checkbox per status.

This changes the view spec (what the lists show at start, and what `s` does), so promote it to an OpenSpec change before building (docs/workflow.md §2).

The board sets the statuses (`statuses:` in its config), so take the checkboxes, and which status counts as done, from there rather than from fixed names.

> [!question] Guess
> Only tasks hide finished items by default; the other lists start with every status checked. `s` opens the popup in every list that has statuses, each list keeping its own choice, as filters do today.

To settle in the proposal: what `S` does once `s` no longer steps; what `c` goes back to (the default, or every status); whether `0` (all items) hides done tasks too; whether the choice is remembered between runs; and what a typed `status:done` shows while Done is unchecked.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 factory view starts with done tasks hidden, and the top bar shows that a status filter is on
- [x] #2 s opens a popup with one checkbox per status of the open list, in the board's order for tasks, checked for the statuses shown now
- [x] #3 Any combination of statuses can be checked, and the list shows only items with a checked status
- [x] #4 The popup works with the keyboard alone, and closing it returns to the list with the same item selected when it is still shown
- [x] #5 Following a link to a done task still shows and selects that task
- [x] #6 The change's proposal settles the open points in the description
- [x] #7 Tests cover the default, the popup and following a link to a hidden task, and docs/user-guide.md describes the default and the keys
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Change view-status-popup. The view model keeps the hidden statuses per list: the task list starts without the board's last status, every other list starts whole. s opens the popup (Space or a click checks, Enter applies, Esc leaves), S shows every status, c goes back to the start, a typed status: term takes over, and a followed link shows its item's status. A task that leaves the list hands the selection to the next one. Checked by model and screen tests, and by driving the AOT build in a pseudo-terminal with keys and clicks. The choices the task left open are marked as guesses in the proposal.
<!-- SECTION:FINAL_SUMMARY:END -->
