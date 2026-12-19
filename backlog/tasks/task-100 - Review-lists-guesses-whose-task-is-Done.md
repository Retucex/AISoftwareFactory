---
id: TASK-100
title: Review lists guesses whose task is Done
status: Done
assignee: []
created_date: '2026-12-16T18:57:39Z'
updated_date: '2026-12-19T20:27:06Z'
labels:
  - build
  - cli
  - link-review
dependencies:
  - TASK-98
documentation:
  - openspec/changes/archive/2026-12-17-link-review/specs/index/spec.md
priority: medium
ordinal: 118000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice 3 of change link-review. Candidate: a > [!question] Guess callout in any .md file outside backlog/ whose text names a task that is now Done, listed with file and line. Spec: 'Settled guesses'.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Scenario has a unit test; callouts spanning several lines are read whole
- [x] #2 Run on this repo: each listed guess settled or left with a reason
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Adds the settled-guess candidate: a Guess callout (all its > lines) in any .md outside backlog/ and dot-folders that names a Done task, listed at file:line. On this repo: the conventions §5.1 TASK-59 callout is checked (the reader accepts any heading level) and became a note; the user-guide refresh guess and the worktree cache guess were reworded to drop the closed task and say what is still open.
<!-- SECTION:FINAL_SUMMARY:END -->
