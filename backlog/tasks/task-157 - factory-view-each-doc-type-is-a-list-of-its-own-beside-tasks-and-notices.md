---
id: TASK-157
title: 'factory view: each doc type is a list of its own, beside tasks and notices'
status: Done
assignee: []
created_date: '2026-12-19T05:33:20Z'
updated_date: '2026-12-19T05:36:31Z'
labels:
  - view-doc-types
  - build
  - cli
dependencies: []
priority: medium
ordinal: 175000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
The owner expected research, ideas, retrospectives and the other doc types at the top level of factory view, next to tasks and decisions. TASK-142 put them behind a type filter inside one docs list, where they are easy to miss. Asked for on 2026-12-19; it replaces the filter in the change view-doc-types, which is not archived or released yet.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Each doc type with docs shows in the top bar as a list of its own, and there is no docs list or type filter
- [x] #2 Number keys open the lists and keep the same number whatever docs exist; every list, also one with no number, can be reached by a key
- [x] #3 Each list keeps its own filter, status filter and sort, and following a link opens the target's own list
- [x] #4 A top bar wider than the terminal wraps instead of hiding its end
- [x] #5 Tests cover the lists, and docs/user-guide.md and the change's proposal and delta spec describe them
- [x] #6 The key legend wraps too when the terminal is too narrow, with each key on the same row as what it does
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Change view-doc-types, replacing TASK-142's type filter. ViewModel lists are now ItemList (a kind, or one doc type): 1 to 9 are fixed, t/T steps through every list in the top bar, and each list keeps its filters. The top bar and key legend wrap to the terminal's width. Checked by unit and screen tests, and by running the AOT build at 160, 80 and 50 columns. The number order and t/T are guesses the owner has not confirmed (proposal).
<!-- SECTION:FINAL_SUMMARY:END -->
