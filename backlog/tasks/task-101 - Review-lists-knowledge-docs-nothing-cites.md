---
id: TASK-101
title: Review lists knowledge docs nothing cites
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
priority: low
ordinal: 119000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice 4 of change link-review. Candidate: a knowledge doc no task, decision, change proposal or other knowledge doc cites by path (the same citation reading as research status, conventions §4.1). Spec: 'Uncited knowledge docs'.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Scenario has a unit test
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Adds the uncited-doc candidate: a knowledge doc (not a repo doc) that no task (open, completed, archived), decision, change proposal (any store, active or archived) or other knowledge doc names by path or by a relative link, and with no tasks: or change: of its own. None on this repo; a probe doc was listed as expected.
<!-- SECTION:FINAL_SUMMARY:END -->
