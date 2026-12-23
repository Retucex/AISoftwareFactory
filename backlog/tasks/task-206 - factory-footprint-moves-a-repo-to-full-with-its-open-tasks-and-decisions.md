---
id: TASK-206
title: factory footprint moves a repo to full, with its open tasks and decisions
status: Done
assignee: []
created_date: '2026-12-23T04:56:33Z'
updated_date: '2026-12-23T20:55:47Z'
labels:
  - ready-for-agent
  - build
  - move-footprint
dependencies:
  - TASK-204
  - TASK-205
references:
  - groma:repos
  - groma:registercommand
  - groma:boardin
documentation:
  - >-
    openspec/changes/archive/2026-12-23-move-footprint/specs/footprint-move/spec.md
  - openspec/changes/archive/2026-12-23-move-footprint/proposal.md
modified_files:
  - tools/factory/Factory.Cli/Backlog/DecisionLinks.cs
  - tools/factory/Factory.Cli/Backlog/LinkCheck.cs
  - tools/factory/Factory.Cli/Commands/FootprintCommand.cs
  - tools/factory/Factory.Cli/Commands/RegisterCommand.cs
  - tools/factory/Factory.Cli/Footprints/BoardCopy.cs
  - tools/factory/Factory.Cli/Footprints/BoardOut.cs
  - tools/factory/Factory.Cli/Footprints/MoveChecks.cs
  - tools/factory/Factory.Cli/Footprints/MoveIn.cs
  - tools/factory/Factory.Cli/Footprints/MovedText.cs
  - tools/factory/Factory.Cli/Footprints/OldNumbers.cs
  - tools/factory/Factory.Cli/Footprints/PreparedMove.cs
  - tools/factory/Factory.Cli/GromaMap.cs
  - tools/factory/Factory.Cli/Program.cs
  - tools/factory/Factory.Tests/BacklogStub.cs
  - tools/factory/Factory.Tests/FootprintBoardTests.cs
  - tools/factory/Factory.Tests/FootprintMoveTests.cs
  - tools/factory/Factory.Tests/MovedTextTests.cs
  - tools/factory/Factory.Tests/RetrospectiveTests.cs
  - tools/factory/Factory.Cli/Footprints/BoardIn.cs
  - tools/factory/Factory.Tests/FootprintBoardTestBase.cs
  - tools/factory/Factory.Tests/FootprintToFullTests.cs
priority: medium
ordinal: 224000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change move-footprint. A team that uses the factory day to day wants its board in the repo. This joins the board move of the slice out of full with the two runs of the slice to specs, in the other direction: the repo gets a board with its own prefix, and the workspace originals are archived when the move is finished. A task can carry the labels of two repos, and a repo whose tasks are in the team tracker cannot be at full.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 End-to-end tests cover the scenarios Specs to full, Task of two repos and GitHub Issues, and the scenarios of Files entering the repo and Changes made before the finish for tasks and decisions
- [x] #2 A test moves a repo none to full to none and finds its open tasks, decisions and specs with the same text, apart from the numbers
- [x] #3 docs/user-guide.md §3 and docs/workflow.md §9 describe the move to full
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
factory footprint <repo> full from none and from specs, in two runs. The first makes the board on the branch (register's backlog init) and recreates the open tasks and the decisions with BoardCopy; .factory/moves/<repo> keeps the originals' blobs and the old and new numbers. The second, once origin's default branch has the board, shows changed, new and finished items, archives the originals through backlog, records the numbers and updates the workspace's docs. New code: Footprints/BoardIn.cs.

.factory/renumbered now has a # line per move: within one move a new number can be another item's old one, so none, full, none, full resolved wrongly without it. In workspace docs a repo's number is written "pilot's TASK-2"; frontmatter and a retrospective's follow-ups keep the archived original's number. factory index takes an archived decision as existing and skips labels of tasks of a repo at full on the workspace's board (delta added to the change's index spec). Checked by hand with the real backlog, openspec, groma and git, none to full to none.
<!-- SECTION:NOTES:END -->
