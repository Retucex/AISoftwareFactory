---
id: TASK-212
title: >-
  Registering a repo makes its board with a short prefix, and a new workspace
  uses TASK
status: Done
assignee: []
created_date: '2026-12-24T03:36:51Z'
updated_date: '2027-01-01T16:31:41Z'
labels:
  - ready-for-agent
  - build
  - short-task-ids
dependencies:
  - TASK-209
  - TASK-210
  - TASK-211
documentation:
  - openspec/changes/archive/2027-01-01-short-task-ids/specs/task-ids/spec.md
  - openspec/changes/archive/2027-01-01-short-task-ids/specs/register/spec.md
  - openspec/changes/archive/2027-01-01-short-task-ids/specs/init/spec.md
modified_files:
  - GLOSSARY.md
  - docs/conventions.md
  - docs/user-guide.md
  - docs/workflow.md
  - skills/factory-footprint/SKILL.md
  - skills/factory-glossary/SKILL.md
  - skills/factory-register/FOLDER.md
  - skills/factory-register/SKILL.md
  - skills/factory-slice/SKILL.md
  - templates/agents/domain-none.md
  - templates/agents/domain-specs.md
  - templates/agents/issue-tracker-backlog.md
  - templates/agents/issue-tracker-github.md
  - templates/task.md
  - templates/workspace/CLAUDE.md
  - tools/factory/Factory.Cli/Commands/InitCommand.cs
  - tools/factory/Factory.Cli/Commands/RefreshCommand.cs
  - tools/factory/Factory.Cli/Commands/RegisterCommand.cs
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
  - tools/factory/Factory.Cli/Program.cs
  - tools/factory/Factory.Cli/Rendered.cs
  - tools/factory/Factory.Tests/BacklogStub.cs
  - tools/factory/Factory.Tests/FootprintBoardTestBase.cs
  - tools/factory/Factory.Tests/FootprintBoardTests.cs
  - tools/factory/Factory.Tests/FootprintLayoutTests.cs
  - tools/factory/Factory.Tests/FootprintMoveInTests.cs
  - tools/factory/Factory.Tests/FootprintMoveTests.cs
  - tools/factory/Factory.Tests/FootprintTestBase.cs
  - tools/factory/Factory.Tests/FootprintToFullTests.cs
  - tools/factory/Factory.Tests/MachineCommandTests.cs
  - tools/factory/Factory.Tests/MovedTextTests.cs
  - tools/factory/Factory.Tests/RefreshTests.cs
  - tools/factory/Factory.Tests/RegisterTests.cs
  - tools/factory/Factory.Tests/RepoTestBase.cs
  - tools/factory/Factory.Cli/Footprints/BoardMove.cs
  - tools/factory/Factory.Cli/Footprints/BoardTool.cs
  - tools/factory/Factory.Cli/Shorts.cs
  - tools/factory/Factory.Tests/OldNumbersTests.cs
  - tools/factory/Factory.Tests/RefreshBoardsTests.cs
priority: high
ordinal: 230000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change short-task-ids. This is what gives a task an ID that names its repo. It comes after the readers, so a board is never made that the commands do not show. Agents are told by the templates where to run backlog, so these change here too.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 End-to-end tests cover the scenarios of the task-ids, register and init deltas
- [x] #2 Agents are sent to the right folder for a repo's tasks by the workspace CLAUDE.md, templates/task.md and the tracker and domain docs
- [x] #3 docs/user-guide.md §2 and §3, conventions §2 and GLOSSARY.md describe the boards and the short
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
register makes the board with the repo's short (--prefix), init always uses TASK, and the templates send agents to the repo's board. Landed with TASK-213 and TASK-214, since refresh and footprint must agree with register on where the board is.
<!-- SECTION:NOTES:END -->
