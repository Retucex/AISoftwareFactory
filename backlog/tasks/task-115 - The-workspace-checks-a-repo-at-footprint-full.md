---
id: TASK-115
title: The workspace checks a repo at footprint full
status: Done
assignee: []
created_date: '2026-12-17T19:44:41Z'
updated_date: '2026-12-19T20:30:27Z'
labels:
  - build
  - cli
  - index-full-repos
dependencies: []
documentation:
  - knowledge/research/onboarding-slice-teensypilot.md
  - openspec/changes/archive/2026-12-19-index-full-repos/specs/index/spec.md
modified_files:
  - docs/user-guide.md
  - docs/workflow.md
  - tools/factory/Factory.Cli/Backlog/LinkCheck.cs
  - tools/factory/Factory.Cli/Backlog/TaskDocs.cs
  - tools/factory/Factory.Cli/Commands/IndexCommand.cs
  - tools/factory/Factory.Cli/Backlog/RepoBoards.cs
  - tools/factory/Factory.Tests/IndexFullRepoTests.cs
ordinal: 133000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
At full, factory index cannot run in the repo (no factory.yml) and, run in the workspace, checks nothing in the repo: its board, its changes, or a workspace idea's change: link into it (onboarding findings 6, 10, 11). Changes index's behaviour, so it needs an OpenSpec change.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 factory index in the workspace checks the board and changes of a repo at full whose checkout it can find
- [x] #2 A workspace idea whose change: names a change in that repo is checked, and a wrong name is reported
- [x] #3 When the checkout can't be found, index says it skipped the repo
- [x] #4 The full tracker doc's factory index instruction works where it says to run it
- [x] #5 End-to-end tests cover a good link, a broken link and a missing checkout
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
factory index covers the board and store of each repo at full, runs from a registered repo, and checks a doc's change:. The tracker doc's 'run factory index' now works at full with no template change.
<!-- SECTION:NOTES:END -->
