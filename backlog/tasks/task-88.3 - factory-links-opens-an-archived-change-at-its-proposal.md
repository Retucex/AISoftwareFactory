---
id: TASK-88.3
title: factory links opens an archived change at its proposal
status: To Do
assignee: []
created_date: '2026-12-16T16:55:50Z'
labels:
  - build
  - cli
  - archived-change-text
dependencies:
  - TASK-88.1
documentation:
  - openspec/changes/archived-change-text/proposal.md
parent_task_id: TASK-88
priority: medium
ordinal: 105000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Spec: links, 'Archived change opens at its proposal'. Carry the archive folder (WorkChange.Folder) onto WorkItem and make Open the proposal's workspace-relative path.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 open is the proposal.md path for an archived change, in the workspace store and in a targets/<repo>/ store, text and --json
- [ ] #2 Unit tests cover both stores
<!-- AC:END -->
