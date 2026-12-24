---
id: TASK-213
title: factory refresh makes the boards an older workspace lacks
status: To Do
assignee: []
created_date: '2026-12-24T03:36:52Z'
labels:
  - ready-for-agent
  - build
  - short-task-ids
dependencies:
  - TASK-212
references:
  - groma:refreshcommand
documentation:
  - openspec/changes/short-task-ids/specs/refresh/spec.md
priority: high
ordinal: 231000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change short-task-ids. Workspaces made before this change have one shared board, whose tasks cannot change prefix. Their repos get boards for new tasks and the old ones finish where they are.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 An end-to-end test covers the refresh delta, --check included
- [ ] #2 docs/user-guide.md says what a person with an older workspace runs and what stays
<!-- AC:END -->
