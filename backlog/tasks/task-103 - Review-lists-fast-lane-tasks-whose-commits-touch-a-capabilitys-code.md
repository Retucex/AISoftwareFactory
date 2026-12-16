---
id: TASK-103
title: Review lists fast-lane tasks whose commits touch a capability's code
status: To Do
assignee: []
created_date: '2026-12-16T18:57:40Z'
labels:
  - build
  - cli
  - link-review
dependencies:
  - TASK-98
documentation:
  - openspec/changes/link-review/specs/index/spec.md
priority: low
ordinal: 121000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice 6 of change link-review. First decide, with the owner, how a capability names its code (a path list in each living spec's Purpose, a map in factory.yml, or groma elements; see the proposal's guess) and record it in conventions. Then the candidate: a Done task with no change label whose TASK-<n> commits touch a capability's code. Spec: 'Possible requirement changes without a change'.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 How a capability names its code is decided and written in conventions.md
- [ ] #2 Scenario has a test on a fixture git repo
- [ ] #3 Run on this repo: top results read by hand, false positives noted in the final summary
<!-- AC:END -->
