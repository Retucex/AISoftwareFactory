---
id: TASK-88.4
title: factory view shows an archived change's text
status: To Do
assignee: []
created_date: '2026-12-16T16:55:51Z'
labels:
  - build
  - cli
  - archived-change-text
dependencies:
  - TASK-88.3
documentation:
  - openspec/changes/archived-change-text/proposal.md
parent_task_id: TASK-88
priority: medium
ordinal: 106000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Spec: view, 'Archived change text'. Add the conventions §5.2 row first, then ItemContent reads proposal.md, design.md and specs/*/spec.md from the archive folder.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 conventions §5.2 has the row: reader, files, why, when it retires
- [ ] #2 The text pane shows proposal, design, then each delta under its spec's name; an empty folder gives a note
- [ ] #3 Unit tests on a fixture archive folder
<!-- AC:END -->
