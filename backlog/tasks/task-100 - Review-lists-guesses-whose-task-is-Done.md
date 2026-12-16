---
id: TASK-100
title: Review lists guesses whose task is Done
status: To Do
assignee: []
created_date: '2026-12-16T18:57:39Z'
labels:
  - build
  - cli
  - link-review
dependencies:
  - TASK-98
documentation:
  - openspec/changes/link-review/specs/index/spec.md
priority: medium
ordinal: 118000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice 3 of change link-review. Candidate: a > [!question] Guess callout in any .md file outside backlog/ whose text names a task that is now Done, listed with file and line. Spec: 'Settled guesses'.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Scenario has a unit test; callouts spanning several lines are read whole
- [ ] #2 Run on this repo: each listed guess settled or left with a reason
<!-- AC:END -->
