---
id: TASK-211
title: factory index, tasks-md and relink use a repo's board in targets/
status: Done
assignee: []
created_date: '2026-12-24T03:36:51Z'
updated_date: '2027-01-01T16:31:40Z'
labels:
  - ready-for-agent
  - build
  - short-task-ids
dependencies:
  - TASK-209
documentation:
  - openspec/changes/archive/2027-01-01-short-task-ids/specs/index/spec.md
  - >-
    openspec/changes/archive/2027-01-01-short-task-ids/specs/item-ownership/spec.md
modified_files:
  - docs/conventions.md
  - docs/user-guide.md
  - docs/workflow.md
  - tools/factory/Factory.Cli/Backlog/DecisionLinks.cs
  - tools/factory/Factory.Cli/Backlog/FastLaneReview.cs
  - tools/factory/Factory.Cli/Backlog/LinkCheck.cs
  - tools/factory/Factory.Cli/Backlog/LinkReview.cs
  - tools/factory/Factory.Cli/Backlog/TaskDocs.cs
  - tools/factory/Factory.Cli/Commands/IndexCommand.cs
  - tools/factory/Factory.Cli/Commands/NextCommand.cs
  - tools/factory/Factory.Cli/Commands/RelinkCommand.cs
  - tools/factory/Factory.Cli/Commands/TasksMdCommand.cs
  - tools/factory/Factory.Cli/Okf/Notices.cs
  - tools/factory/Factory.Cli/Okf/ResearchStatus.cs
  - tools/factory/Factory.Cli/Repos.cs
  - tools/factory/Factory.Cli/Work/BoardWatch.cs
  - tools/factory/Factory.Cli/Work/WorkLoader.cs
  - tools/factory/Factory.Tests/IndexFullRepoTests.cs
  - tools/factory/Factory.Tests/RelinkTests.cs
  - tools/factory/Factory.Tests/TasksMdRepoTests.cs
priority: high
ordinal: 229000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change short-task-ids. A change of a repo at none has its slices on the repo's board, so tasks.md and the documentation links must come from there, and index must check that board as it checks the workspace's.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Tests cover the scenarios of the index delta and item-ownership's Repo at none
- [x] #2 tasks-md and relink for a change in targets/<repo>/ use that repo's board, and the workspace's board too while it holds tasks labelled with the change
- [x] #3 docs/workflow.md §4 and conventions §5 say which board holds a task
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
index checks the boards in targets/ together with the workspace's: a task there counts as labelled with its repo. Decisions go by board ("shop's decision-1"). tasks-md and relink use the change's repo's board and the workspace's. Notices and research status read the boards too. New warning: an open task of one repo on the workspace's board when that repo has its own.
<!-- SECTION:NOTES:END -->
