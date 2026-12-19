---
id: TASK-142
title: 'factory view: views per doc type (research, retrospectives, ideas, ...)'
status: Done
assignee: []
created_date: '2026-12-18T00:18:37Z'
updated_date: '2026-12-19T00:09:13Z'
labels:
  - view-doc-types
  - build
  - cli
dependencies: []
priority: medium
ordinal: 160000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
factory view shows every OKF doc the same way. Give research, retrospectives, ideas and other types a view that suits each one. Apply the fast-lane test first: this probably changes a requirement, so it would go through an OpenSpec change.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The proposal says what each doc type's view shows and why
- [x] #2 Each type in the conventions registry has its own view or is listed as using the default
- [x] #3 A doc with missing or empty sections still opens
- [x] #4 Tests cover each view, and docs/user-guide.md describes them
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Change view-doc-types. The docs list has a type filter (t/T). With one type listed, rows drop the folder and show that type's columns; a doc's heading shows its description and its type's facts, with a retrospective's findings counted from its body (Tui/DocView.cs holds the table). Notices keep their own list. Checked by view model tests and by running the AOT build in a terminal. The columns and facts are guesses the owner has not confirmed (proposal).
<!-- SECTION:FINAL_SUMMARY:END -->
