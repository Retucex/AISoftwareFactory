---
id: TASK-99
title: >-
  Review lists decision tasks with no decision and proposals with no Decisions
  line
status: To Do
assignee: []
created_date: '2026-12-16T18:57:38Z'
labels:
  - build
  - cli
  - link-review
dependencies:
  - TASK-98
  - TASK-95
documentation:
  - openspec/changes/link-review/specs/index/spec.md
priority: medium
ordinal: 117000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice 2 of change link-review. Candidates: a Done task labelled decision that no decision's Related list names; a change whose proposal has no Decisions: line (reusing the reader from TASK-95). Specs: 'Decision tasks with no decision', 'Proposals with no Decisions line'.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Each scenario has a unit test
- [ ] #2 Run on this repo: candidates resolved or left with a reason in the task's final summary
<!-- AC:END -->
