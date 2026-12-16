---
id: TASK-94
title: Doctor reports how far a referenced store's clone is behind
status: Done
assignee: []
created_date: '2026-12-16T18:48:44Z'
updated_date: '2026-12-16T19:53:02Z'
labels:
  - build
  - cli
  - referenced-stores
dependencies:
  - TASK-92
priority: low
ordinal: 112000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice 3 of change referenced-stores (decision-14). For each registered git: store, doctor fetches its clone and warns how many commits it is behind its ref (ref:, else the remote's default branch). Never pulls, checks out or changes the clone; a failed fetch is a warning. Spec: requirement 'Referenced store freshness reported'.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A clone 3 commits behind gets a warning naming the count; the clone's branch and working tree are unchanged; doctor still exits 0 if nothing else is wrong
- [x] #2 A failed fetch warns that freshness was not checked and does not fail doctor
- [x] #3 distribution.md §3 and user-guide.md say doctor reports staleness and never pulls
<!-- AC:END -->
