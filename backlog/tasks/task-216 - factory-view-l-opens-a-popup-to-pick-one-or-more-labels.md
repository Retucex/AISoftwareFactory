---
id: TASK-216
title: 'factory view: l opens a popup to pick one or more labels'
status: To Do
assignee: []
created_date: '2026-12-25T12:49:51Z'
labels:
  - ready-for-agent
  - build
  - view-label-popup
dependencies: []
references:
  - groma:viewmodel
  - groma:viewapp
documentation:
  - openspec/changes/view-label-popup/specs/view/spec.md
priority: medium
ordinal: 234000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change view-label-popup. In the task list, l and L step through the labels one at a time. With a label per change, reaching the wanted one takes many presses, and two labels cannot be shown together without typing label: terms. The status popup (s) is the model to follow, and its code the one to share. The proposal's Guess callout lists the choices the owner has not confirmed.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 l opens a popup with a checkbox per label; checking one or more and pressing Enter lists only the tasks with any of them
- [ ] #2 The popup has a key that clears the selection, and Esc leaves the list as it was
- [ ] #3 Pressing l or L no longer steps through labels
- [ ] #4 Tests cover each scenario of the delta spec
- [ ] #5 docs/user-guide.md and the view's key legend describe the popup, its keys and L
<!-- AC:END -->
