---
id: TASK-11
title: 'Greenfield slice: new product from idea to first merged PR in a new repo'
status: To Do
assignee: []
created_date: '2026-12-11T15:57:39Z'
updated_date: '2026-12-18T04:40:19Z'
labels:
  - build
  - ready-for-human
dependencies:
  - TASK-12
priority: high
ordinal: 11000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Start from an idea with no repo. Take it through requirements and promotion, where promotion creates the repo (docs/workflow.md §2), then slice, build and merge one PR. Record what broke in a knowledge doc. Owner picks the idea.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 The idea doc's Requirements section is filled in before promotion
- [ ] #2 Promotion creates the repo, and the change validates with --strict
- [ ] #3 Every slice carries the change label, and at least one is Done
- [ ] #4 One PR is merged in the new repo
- [ ] #5 A knowledge doc lists what broke, and each finding has a task or a reason for no action
<!-- AC:END -->
