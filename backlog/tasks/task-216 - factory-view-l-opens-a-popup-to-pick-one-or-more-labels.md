---
id: TASK-216
title: 'factory view: l opens a popup to pick one or more labels'
status: Done
assignee: []
created_date: '2026-12-25T12:49:51Z'
updated_date: '2026-12-25T12:56:50Z'
labels:
  - ready-for-agent
  - build
  - view-label-popup
dependencies: []
references:
  - groma:viewmodel
  - groma:viewapp
documentation:
  - openspec/changes/archive/2026-12-25-view-label-popup/specs/view/spec.md
modified_files:
  - tools/factory/Factory.Cli/Tui/ViewApp.cs
  - tools/factory/Factory.Cli/Tui/ViewModel.cs
  - tools/factory/Factory.Tests/ViewAppTests.cs
  - tools/factory/Factory.Tests/ViewModelTests.cs
  - docs/user-guide.md
priority: medium
ordinal: 234000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change view-label-popup. In the task list, l and L step through the labels one at a time. With a label per change, reaching the wanted one takes many presses, and two labels cannot be shown together without typing label: terms. The status popup (s) is the model to follow, and its code the one to share. The proposal's Guess callout lists the choices the owner has not confirmed.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 l opens a popup with a checkbox per label; checking one or more and pressing Enter lists only the tasks with any of them
- [x] #2 The popup has a key that clears the selection, and Esc leaves the list as it was
- [x] #3 Pressing l or L no longer steps through labels
- [x] #4 Tests cover each scenario of the delta spec
- [x] #5 docs/user-guide.md and the view's key legend describe the popup, its keys and L
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
The status and label popups share one checkbox popup (ViewApp.Check). Its list has typing-to-search turned off, which otherwise takes c before the popup sees it. The owner confirmed the proposal's guesses.
<!-- SECTION:NOTES:END -->
