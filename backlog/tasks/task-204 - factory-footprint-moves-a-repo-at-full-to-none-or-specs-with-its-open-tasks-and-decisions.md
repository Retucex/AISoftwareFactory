---
id: TASK-204
title: >-
  factory footprint moves a repo at full to none or specs, with its open tasks
  and decisions
status: Done
assignee: []
created_date: '2026-12-23T04:56:31Z'
updated_date: '2026-12-23T20:55:47Z'
labels:
  - ready-for-agent
  - build
  - move-footprint
dependencies:
  - TASK-203
references:
  - groma:repos
  - groma:elsewhere
documentation:
  - >-
    openspec/changes/archive/2026-12-23-move-footprint/specs/footprint-move/spec.md
  - openspec/changes/archive/2026-12-23-move-footprint/proposal.md
modified_files:
  - docs/conventions.md
  - docs/user-guide.md
  - openspec/changes/move-footprint/proposal.md
  - openspec/changes/move-footprint/specs/index/spec.md
  - tools/factory/Factory.Cli/Backlog/DecisionLinks.cs
  - tools/factory/Factory.Cli/Commands/FootprintCommand.cs
  - tools/factory/Factory.Cli/Footprints/BoardCopy.cs
  - tools/factory/Factory.Cli/Footprints/BoardItems.cs
  - tools/factory/Factory.Cli/Footprints/BoardOut.cs
  - tools/factory/Factory.Cli/Footprints/MoveChecks.cs
  - tools/factory/Factory.Cli/Footprints/MoveOut.cs
  - tools/factory/Factory.Cli/Footprints/MovedText.cs
  - tools/factory/Factory.Cli/Footprints/OldNumbers.cs
  - tools/factory/Factory.Cli/Footprints/ProductRepo.cs
  - tools/factory/Factory.Cli/Footprints/RepoDocEdit.cs
  - tools/factory/Factory.Cli/GromaMap.cs
  - tools/factory/Factory.Tests/BacklogStub.cs
  - tools/factory/Factory.Tests/FootprintBoardTests.cs
  - tools/factory/Factory.Tests/FootprintTestBase.cs
  - tools/factory/Factory.Tests/MovedTextTests.cs
  - tools/factory/Factory.Tests/RepoTestBase.cs
priority: medium
ordinal: 222000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change move-footprint. At full the board is in the repo, and Backlog.md cannot move a task to another board. Open tasks and all decisions are recreated on the workspace board through its commands and get new numbers; finished tasks stay in git history. Copying the files was ruled out, because conventions §5.2 allows no write to a tool file. The two boards can use the same numbers, so only mentions that mean the moved item may be updated.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 End-to-end tests cover each scenario of Move to another footprint for a repo leaving full, and those of Open tasks recreated, Decisions recreated and Old numbers updated that go to the workspace
- [x] #2 A test compares an open task with notes, comments, a checked criterion, a dependency and a documentation path before and after the move
- [x] #3 After the move, factory index --check passes and factory next in the repo lists the moved tasks
- [x] #4 docs/user-guide.md §3 says what happens to finished tasks and how to find them again
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
factory footprint moves a repo from full to none and to specs. BoardCopy recreates open tasks and all decisions through backlog create and edit, creating every item first so that numbers are known, then writing texts, and reads each task back to warn about anything backlog did not take. MovedText rewrites numbers and links in one pass; OldNumbers updates specs, open changes, glossary and the workspace's docs, there only where the number can mean nothing else, and lists the rest. BoardOut puts these together for a move out of full.

Two index checks changed, or index --check would fail after a move: .factory/renumbered records old and new numbers, by which an archived change's old decision number is read, and change: and spec: entries of a decision of a repo at specs are not checked (delta spec index added). A Related entry for a finished task becomes "pilot's TASK-1".

Refusals added: a label only the repo's board lists (no backlog command sets labels), auto_commit in the workspace, a checked out branch without backlog/. Not carried over: dates, milestones, drafts and Backlog.md docs; the command and the user guide say so.

Checked with the real backlog 1.57.4 too: FACTORY_TEST_BACKLOG=<its binary> runs FootprintBoardTests with it, and both moves were run by hand in a scratch home with the real backlog, openspec and groma.
<!-- SECTION:NOTES:END -->
