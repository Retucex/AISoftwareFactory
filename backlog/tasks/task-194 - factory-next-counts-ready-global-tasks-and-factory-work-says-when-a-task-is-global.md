---
id: TASK-194
title: >-
  factory next counts ready global tasks, and factory work says when a task is
  global
status: In Progress
assignee: []
created_date: '2026-12-23T04:20:46Z'
updated_date: '2026-12-23T05:25:07Z'
labels:
  - ready-for-agent
  - build
  - global-work
dependencies:
  - TASK-193
  - TASK-189
  - TASK-190
references:
  - groma:nextcommand
  - groma:workgraph
documentation:
  - openspec/changes/global-work/specs/next/spec.md
  - openspec/changes/global-work/specs/work/spec.md
  - openspec/changes/global-work/specs/item-ownership/spec.md
  - openspec/changes/global-work/proposal.md
priority: medium
ordinal: 212000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change global-work. A session in a repo lists only that repo work, so a person there does not learn that global tasks are ready. And a global task has no checkout or repo doc, so factory work has to say what its context is instead. Builds on the closing line of factory next from TASK-189 and on the command from TASK-190.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 End-to-end tests cover each scenario of the next and work deltas
- [ ] #2 A test covers the closing line of factory next when both other repos and global have ready tasks
- [ ] #3 docs/user-guide.md describes the count and what factory work prints for a global task
<!-- AC:END -->
