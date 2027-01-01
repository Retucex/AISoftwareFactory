---
id: TASK-214
title: factory footprint moves a repo's board whole, with every number kept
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
  - groma:boardin
documentation:
  - >-
    openspec/changes/archive/2027-01-01-short-task-ids/specs/footprint-move/spec.md
modified_files:
  - docs/conventions.md
  - docs/user-guide.md
  - docs/workflow.md
  - skills/factory-footprint/SKILL.md
  - tools/factory/Factory.Cli/FootprintLayout.cs
  - tools/factory/Factory.Cli/Footprints/BoardCopy.cs
  - tools/factory/Factory.Cli/Footprints/BoardIn.cs
  - tools/factory/Factory.Cli/Footprints/BoardItems.cs
  - tools/factory/Factory.Cli/Footprints/BoardOut.cs
  - tools/factory/Factory.Cli/Footprints/MoveChecks.cs
  - tools/factory/Factory.Cli/Footprints/MoveIn.cs
  - tools/factory/Factory.Cli/Footprints/MoveOut.cs
  - tools/factory/Factory.Cli/Footprints/MovedText.cs
  - tools/factory/Factory.Cli/Footprints/OldNumbers.cs
  - tools/factory/Factory.Cli/Footprints/PreparedMove.cs
  - tools/factory/Factory.Cli/Footprints/ProductRepo.cs
  - tools/factory/Factory.Cli/Footprints/RepoDocEdit.cs
  - tools/factory/Factory.Tests/FootprintBoardTestBase.cs
  - tools/factory/Factory.Tests/FootprintBoardTests.cs
  - tools/factory/Factory.Tests/FootprintLayoutTests.cs
  - tools/factory/Factory.Tests/FootprintMoveInTests.cs
  - tools/factory/Factory.Tests/FootprintMoveTests.cs
  - tools/factory/Factory.Tests/FootprintTestBase.cs
  - tools/factory/Factory.Tests/FootprintToFullTests.cs
  - tools/factory/Factory.Tests/MovedTextTests.cs
  - tools/factory/Factory.Cli/Footprints/BoardMove.cs
  - tools/factory/Factory.Cli/Footprints/BoardTool.cs
  - tools/factory/Factory.Tests/OldNumbersTests.cs
priority: high
ordinal: 232000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change short-task-ids. A move to or from full recreates open tasks and decisions under new numbers, since they came from a shared board. With a board per repo the folder moves as openspec/ does.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 End-to-end tests cover the scenarios of the footprint-move delta
- [x] #2 A test moves a repo none to full to none and finds every task and decision, finished ones included, with the same IDs
- [x] #3 The code that recreates and renumbers items is gone
- [x] #4 docs/user-guide.md §3, workflow §8 and conventions §5.2 describe the move
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
backlog/ moves whole in both directions (Footprints/BoardMove.cs), then paths of open tasks are updated through backlog. BoardCopy, BoardIn, BoardOut, BoardItems and MovedText are gone; OldNumbers only reads earlier records. A move prepared by an earlier version is refused with the way to give it up. Board tests also pass against the real Backlog.md 1.57.4.
<!-- SECTION:NOTES:END -->
