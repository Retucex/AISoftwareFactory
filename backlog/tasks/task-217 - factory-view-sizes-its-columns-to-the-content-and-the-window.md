---
id: TASK-217
title: factory view sizes its columns to the content and the window
status: Done
assignee: []
created_date: '2027-01-01T15:35:59Z'
updated_date: '2027-01-01T15:40:25Z'
labels:
  - ready-for-agent
  - build
  - view-column-widths
dependencies: []
references:
  - groma:viewmodel
  - groma:viewapp
documentation:
  - openspec/changes/archive/2027-01-01-view-column-widths/specs/view/spec.md
modified_files:
  - tools/factory/Factory.Cli/Tui/ViewModel.cs
  - tools/factory/Factory.Cli/Tui/ViewApp.cs
  - tools/factory/Factory.Tests/ViewModelTests.cs
  - tools/factory/Factory.Tests/ViewAppTests.cs
  - docs/user-guide.md
priority: medium
ordinal: 235000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change view-column-widths. Names are cut to 24 characters even on an empty wide screen, so in a workspace with several repos most specs and changes cannot be read in the list (found in personal-factory, 2027-01-01).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Each scenario of the delta spec has a test
- [x] #2 The user guide says how columns are sized
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Columns are as wide as their longest value; when a row does not fit, the widest give way, and the widths are worked out again on a resize. A task's ID takes at most 24 characters, and no ID or name is cut below that. Tried on personal-factory at 150 and 90 columns.
<!-- SECTION:FINAL_SUMMARY:END -->
