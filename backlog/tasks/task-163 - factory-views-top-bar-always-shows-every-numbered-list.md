---
id: TASK-163
title: factory view's top bar always shows every numbered list
status: Done
assignee: []
created_date: '2026-12-19T19:46:41Z'
updated_date: '2026-12-19T20:27:10Z'
labels:
  - ready-for-agent
  - view-numbered-lists
  - build
  - cli
dependencies: []
references:
  - groma:viewmodel
documentation:
  - openspec/changes/archive/2026-12-19-view-numbered-lists/specs/view/spec.md
modified_files:
  - tools/factory/Factory.Cli/Tui/ViewModel.cs
  - tools/factory/Factory.Tests/ViewModelTests.cs
  - tools/factory/Factory.Tests/ViewAppTests.cs
  - docs/user-guide.md
priority: medium
ordinal: 181000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change view-numbered-lists. In a workspace with no questions the top bar jumps from 5 ideas to 7 research, and 6 questions appears only while it is open, so a person cannot see what 6 does.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 With no questions, the top bar shows 6 questions at the start, and a screen test covers it
- [x] #2 A doc type without a number key shows only when it has docs
- [x] #3 docs/user-guide.md says which lists the top bar shows
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Change view-numbered-lists. ViewModel.Lists() returns every numbered list, then other doc types with docs. t/T step through the same lists, so they stop at empty numbered ones. Covered by view model tests and a screen test; all tests pass against the AOT build.
<!-- SECTION:FINAL_SUMMARY:END -->
