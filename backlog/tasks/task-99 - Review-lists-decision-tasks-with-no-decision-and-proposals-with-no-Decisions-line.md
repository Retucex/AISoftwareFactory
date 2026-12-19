---
id: TASK-99
title: >-
  Review lists decision tasks with no decision and proposals with no Decisions
  line
status: Done
assignee: []
created_date: '2026-12-16T18:57:38Z'
updated_date: '2026-12-19T20:27:05Z'
labels:
  - build
  - cli
  - link-review
dependencies:
  - TASK-98
  - TASK-95
documentation:
  - openspec/changes/archive/2026-12-17-link-review/specs/index/spec.md
priority: medium
ordinal: 117000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice 2 of change link-review. Candidates: a Done task labelled decision that no decision's Related list names; a change whose proposal has no Decisions: line (reusing the reader from TASK-95). Specs: 'Decision tasks with no decision', 'Proposals with no Decisions line'.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Each scenario has a unit test
- [x] #2 Run on this repo: candidates resolved or left with a reason in the task's final summary
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Adds the decision-task-with-no-decision and proposal-with-no-decisions-line candidates. On this repo: TASK-15, 16 and 17 named in decision-7, 8 and 9's Related lists (their contexts cite them); archived proposals archived-change-text and openspec-checks got 'Decisions: none.' (neither builds a decision).
<!-- SECTION:FINAL_SUMMARY:END -->
