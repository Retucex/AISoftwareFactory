---
id: TASK-210
title: factory view and factory links show a repo's board in targets/
status: Done
assignee: []
created_date: '2026-12-24T03:36:50Z'
updated_date: '2027-01-01T16:31:40Z'
labels:
  - ready-for-agent
  - build
  - short-task-ids
dependencies:
  - TASK-209
documentation:
  - openspec/changes/archive/2027-01-01-short-task-ids/specs/view/spec.md
  - openspec/changes/archive/2027-01-01-short-task-ids/specs/links/spec.md
  - >-
    openspec/changes/archive/2027-01-01-short-task-ids/specs/item-ownership/spec.md
modified_files:
  - docs/conventions.md
  - docs/user-guide.md
  - tools/factory/Factory.Cli/Backlog/DecisionLinks.cs
  - tools/factory/Factory.Cli/Commands/LinksCommand.cs
  - tools/factory/Factory.Cli/Work/BoardWatch.cs
  - tools/factory/Factory.Cli/Work/ItemContent.cs
  - tools/factory/Factory.Cli/Work/WorkGraph.cs
  - tools/factory/Factory.Cli/Work/WorkLoader.cs
  - tools/factory/Factory.Cli/Work/WorkReader.cs
  - tools/factory/Factory.Tests/LinksRepoTests.cs
  - tools/factory/Factory.Tests/ViewReposTests.cs
priority: high
ordinal: 228000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change short-task-ids. The view lists only the boards of repos at full beside the workspace's, so tasks on a board in targets/ would be invisible there, and links would say the ID does not exist.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Tests cover the scenarios of the view and links deltas, with targets/<repo>/backlog/ made by hand
- [x] #2 An edit in the view of a task on such a board runs backlog in targets/<repo>/
- [x] #3 docs/user-guide.md's tables of boards read are right for every footprint
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
WorkLoader reads the boards in targets/ beside the workspace's (index leaves them out until TASK-211: it keys decisions by ID alone). An ID in a workspace doc means the workspace's task, else the one on a board in targets/. links --repo narrows IDs to a board.
<!-- SECTION:NOTES:END -->
