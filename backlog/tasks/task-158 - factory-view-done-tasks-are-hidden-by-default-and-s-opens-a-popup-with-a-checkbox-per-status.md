---
id: TASK-158
title: >-
  factory view: done tasks are hidden by default, and s opens a popup with a
  checkbox per status
status: To Do
assignee: []
created_date: '2026-12-19T16:07:16Z'
labels:
  - build
  - cli
dependencies: []
references:
  - groma:viewapp
  - groma:viewmodel
documentation:
  - openspec/specs/view/spec.md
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
- [ ] #1 factory view starts with done tasks hidden, and the top bar shows that a status filter is on
- [ ] #2 s opens a popup with one checkbox per status of the open list, in the board's order for tasks, checked for the statuses shown now
- [ ] #3 Any combination of statuses can be checked, and the list shows only items with a checked status
- [ ] #4 The popup works with the keyboard alone, and closing it returns to the list with the same item selected when it is still shown
- [ ] #5 Following a link to a done task still shows and selects that task
- [ ] #6 The change's proposal settles the open points in the description
- [ ] #7 Tests cover the default, the popup and following a link to a hidden task, and docs/user-guide.md describes the default and the keys
<!-- AC:END -->
