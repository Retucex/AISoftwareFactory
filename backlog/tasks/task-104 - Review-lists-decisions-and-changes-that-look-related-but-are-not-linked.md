---
id: TASK-104
title: Review lists decisions and changes that look related but are not linked
status: To Do
assignee: []
created_date: '2026-12-16T18:57:40Z'
labels:
  - build
  - cli
  - link-review
dependencies:
  - TASK-98
  - TASK-95
documentation:
  - openspec/changes/link-review/specs/index/spec.md
priority: low
ordinal: 122000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice 7 of change link-review. Candidate: a decision and a change that do not name each other and whose texts overlap strongly, ranked by score. Start from shared rare terms in titles and bodies plus close creation dates (the proposal's guess), tune on this repo before shipping. Spec: 'Possibly related decisions and changes'.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Scenario has a unit test on fixture texts
- [ ] #2 Score tuned on this repo: the top results read by hand and the cut-off recorded in the final summary
<!-- AC:END -->
