---
id: TASK-88.3
title: factory links opens an archived change at its proposal
status: Done
assignee: []
created_date: '2026-12-16T16:55:50Z'
updated_date: '2026-12-19T20:27:03Z'
labels:
  - build
  - cli
  - archived-change-text
dependencies:
  - TASK-88.1
documentation:
  - openspec/changes/archive/2026-12-16-archived-change-text/proposal.md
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
- [x] #1 open is the proposal.md path for an archived change, in the workspace store and in a targets/<repo>/ store, text and --json
- [x] #2 Unit tests cover both stores
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
WorkItem carries an archived change's folder; Open is its proposal.md path (targets/<repo>/ prefixed for a target store), in text and --json; schemaVersion unchanged. Tests for both stores and the graph.
<!-- SECTION:FINAL_SUMMARY:END -->
