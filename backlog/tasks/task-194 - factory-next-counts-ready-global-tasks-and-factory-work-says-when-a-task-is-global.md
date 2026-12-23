---
id: TASK-194
title: >-
  factory next counts ready global tasks, and factory work says when a task is
  global
status: Done
assignee: []
created_date: '2026-12-23T04:20:46Z'
updated_date: '2026-12-23T05:33:00Z'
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
  - openspec/changes/archive/2026-12-23-global-work/specs/next/spec.md
  - openspec/changes/archive/2026-12-23-global-work/specs/work/spec.md
  - openspec/changes/archive/2026-12-23-global-work/specs/item-ownership/spec.md
  - openspec/changes/archive/2026-12-23-global-work/proposal.md
modified_files:
  - docs/conventions.md
  - docs/user-guide.md
  - skills/factory/SKILL.md
  - tools/factory/Factory.Cli/Commands/NextCommand.cs
  - tools/factory/Factory.Cli/Commands/WorkCommand.cs
  - tools/factory/Factory.Tests/NextRepoTests.cs
  - tools/factory/Factory.Tests/WorkTests.cs
priority: medium
ordinal: 212000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change global-work. A session in a repo lists only that repo work, so a person there does not learn that global tasks are ready. And a global task has no checkout or repo doc, so factory work has to say what its context is instead. Builds on the closing line of factory next from TASK-189 and on the command from TASK-190.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 End-to-end tests cover each scenario of the next and work deltas
- [x] #2 A test covers the closing line of factory next when both other repos and global have ready tasks
- [x] #3 docs/user-guide.md describes the count and what factory work prints for a global task
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
factory next counts the ready global tasks in NextCommand.ReadyElsewhere (now OtherReady: InRepos and Global) from the workspace board it already read, and NextCommand.Elsewhere words the closing line. factory work takes a task's repos from ItemOwners (WorkCommand.MatchOf), so a task on a repo's own board is only that repo's, whatever its labels. Known gap in the delta: a repo at full that is the workspace's only registered repo gets no global count, because next reads no workspace board there and counting would add that read at every session start. docs/user-guide.md says so.

On merging, the gap named above was closed: a repo at full that is the only registered one gets the global count too, as the delta says. next then reads the workspace's board there as well, beside the repo's own.
<!-- SECTION:NOTES:END -->
