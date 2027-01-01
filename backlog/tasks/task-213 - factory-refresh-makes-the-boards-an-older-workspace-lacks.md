---
id: TASK-213
title: factory refresh makes the boards an older workspace lacks
status: Done
assignee: []
created_date: '2026-12-24T03:36:52Z'
updated_date: '2027-01-01T16:31:41Z'
labels:
  - ready-for-agent
  - build
  - short-task-ids
dependencies:
  - TASK-212
references:
  - groma:refreshcommand
documentation:
  - openspec/changes/archive/2027-01-01-short-task-ids/specs/refresh/spec.md
modified_files:
  - tools/factory/Factory.Cli/Commands/RefreshCommand.cs
  - tools/factory/Factory.Cli/FootprintLayout.cs
  - tools/factory/Factory.Tests/RefreshBoardsTests.cs
  - docs/user-guide.md
priority: high
ordinal: 231000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change short-task-ids. Workspaces made before this change have one shared board, whose tasks cannot change prefix. Their repos get boards for new tasks and the old ones finish where they are.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 An end-to-end test covers the refresh delta, --check included
- [x] #2 docs/user-guide.md says what a person with an older workspace runs and what stays
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
refresh makes missing boards with the default short, names those it cannot, and updates register's sentence in the repo doc.
<!-- SECTION:NOTES:END -->
