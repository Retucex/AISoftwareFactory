---
id: TASK-137
title: factory index checks retrospective follow-ups
status: To Do
assignee: []
created_date: '2026-12-17T23:42:23Z'
labels:
  - build
  - retrospectives
dependencies:
  - TASK-136
references:
  - groma:indexcommand
documentation:
  - openspec/changes/retrospectives/specs/index/spec.md
priority: medium
ordinal: 155000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change retrospectives. Nothing lost: every finding has a follow-up that exists.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 index fails on a finding with no F<n> follow-up, naming the retrospective and the finding
- [ ] #2 index fails on a follow-up task or decision ID that names nothing, reusing the Related-entry resolution
- [ ] #3 index warns, never failing --check, when an open retrospective is settled; whether its tasks are Done does not matter
- [ ] #4 end-to-end tests for each case; docs/conventions.md describes the checks
<!-- AC:END -->
