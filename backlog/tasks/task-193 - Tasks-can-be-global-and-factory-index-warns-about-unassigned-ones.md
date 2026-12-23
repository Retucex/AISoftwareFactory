---
id: TASK-193
title: Tasks can be global, and factory index warns about unassigned ones
status: In Progress
assignee: []
created_date: '2026-12-23T04:20:46Z'
updated_date: '2026-12-23T05:17:06Z'
labels:
  - ready-for-agent
  - build
  - global-work
dependencies:
  - TASK-190
references:
  - groma:indexcommand
  - groma:linkcheck
  - groma:registercommand
  - groma:workgraph
documentation:
  - openspec/changes/global-work/specs/item-ownership/spec.md
  - openspec/changes/global-work/specs/index/spec.md
  - openspec/changes/global-work/specs/register/spec.md
  - openspec/changes/global-work/proposal.md
priority: medium
ordinal: 211000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change global-work. Some work belongs to no repo, and today such a task looks the same as one whose repo label was forgotten. The label global says it on purpose, and factory index warns about an open task with neither. This slice also builds the one rule for what a task, doc, decision, change or spec belongs to (item-ownership), which the view and factory next use later. It waits for TASK-190 because both add a line to the workspace CLAUDE.md template, which has a size limit.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 End-to-end tests cover each scenario of the index and register deltas, on a workspace with registered repos and on one with none
- [ ] #2 Unit tests cover each scenario of the delta spec item-ownership
- [ ] #3 The workspace CLAUDE.md template and templates/agents/issue-tracker-*.md ask for a repo name or global on every task, and the hook output still passes the size test of TASK-186
- [ ] #4 docs/workflow.md §4, docs/conventions.md §4 and §5 and docs/user-guide.md describe the label and what counts as global
- [ ] #5 factory index --check on this repo, which registers no repo, reports no unassigned task
<!-- AC:END -->
