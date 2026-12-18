---
id: TASK-153
title: factory index warns about open tasks with no acceptance criteria
status: Done
assignee: []
created_date: '2026-12-18T04:37:58Z'
updated_date: '2026-12-18T05:13:41Z'
labels:
  - build
  - task-template
dependencies: []
references:
  - groma:indexcommand
  - groma:linkcheck
documentation:
  - openspec/changes/archive/2026-12-18-task-template/specs/index/spec.md
priority: medium
ordinal: 171000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change task-template. The template and instructions say every task has acceptance criteria, but an agent can still skip them, and nothing shows it: 11 open tasks had none on 2026-12-17. The count is in backlog task list --json (acceptanceCriteriaCount), which LinkCheck already reads.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 factory index names each open task with no acceptance criteria and the command that adds one
- [x] #2 factory index --check still passes when that is the only warning
- [x] #3 Done tasks and the labels the spec lists are skipped
- [x] #4 An end-to-end test on a fixture board covers each scenario of the delta spec
- [x] #5 docs/workflow.md §4 and docs/user-guide.md describe the warning
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
factory index warns about each open task with no acceptance criteria and names the command that adds one; --check still passes. Done tasks, maps, decision tasks and needs-triage tasks are skipped. Covered by an end-to-end test, and tried on a scratch board with the real Backlog.md.
<!-- SECTION:FINAL_SUMMARY:END -->
