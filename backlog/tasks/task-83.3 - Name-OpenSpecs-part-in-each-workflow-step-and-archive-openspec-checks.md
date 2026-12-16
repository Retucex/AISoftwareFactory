---
id: TASK-83.3
title: Name OpenSpec's part in each workflow step, and archive openspec-checks
status: Done
assignee: []
created_date: '2026-12-16T16:30:24Z'
updated_date: '2026-12-16T16:36:28Z'
labels:
  - build
  - docs
dependencies:
  - TASK-83.2
  - TASK-83.4
  - TASK-83.5
  - TASK-83.6
parent_task_id: TASK-83
priority: high
ordinal: 97000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
workflow.md §2 names, for each step, the OpenSpec command or file it reads or writes; user-guide.md follows. Once the openspec-checks slices are Done, run factory tasks-md and openspec archive openspec-checks, so its deltas merge into the living specs.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 workflow.md §2 names the OpenSpec command or file for each step
- [x] #2 openspec-checks is archived and factory index --check passes
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
workflow.md §2 names OpenSpec's command or file at each step, and the fast-lane test's place; §4 and user-guide §5 describe the new index checks. openspec-checks archived (2026-12-16); its deltas merged into index, init and register specs; factory index --check passes.
<!-- SECTION:FINAL_SUMMARY:END -->
