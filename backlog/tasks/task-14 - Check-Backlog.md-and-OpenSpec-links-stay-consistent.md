---
id: TASK-14
title: Check Backlog.md and OpenSpec links stay consistent
status: To Do
assignee: []
created_date: '2026-12-12T01:06:06Z'
labels:
  - build
dependencies: []
references:
  - docs/workflow.md
  - docs/conventions.md
  - tools/factory/factory
priority: low
ordinal: 22000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Nothing keeps Backlog.md tasks and OpenSpec changes consistent today; they are joined only by the <change-name> label (workflow.md §2, §4). Add a check that catches two drifts: (1) a change-name label on a task that names no active or archived OpenSpec change (typo or rename); (2) an OpenSpec change archived while slice tasks labelled with it are still open. Decide whether it lives in factory doctor or the index script (TASK-1). Report only; never edit either tool's files (conventions.md §1 rule 4).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 A task labelled with a change name that matches no active or archived OpenSpec change is reported
- [ ] #2 An archived OpenSpec change that still has open slice tasks is reported
- [ ] #3 The check reads both tools through their CLIs only
- [ ] #4 Where the check lives is recorded and documented in workflow.md
- [ ] #5 Tests cover both drift cases and a clean case
<!-- AC:END -->
