---
id: TASK-203
title: factory footprint moves a repo from specs to none
status: Done
assignee: []
created_date: '2026-12-23T04:56:31Z'
updated_date: '2026-12-23T20:55:46Z'
labels:
  - ready-for-agent
  - build
  - move-footprint
dependencies:
  - TASK-202
references:
  - groma:program
  - groma:repos
  - groma:machine
  - groma:elsewhere
  - groma:gromamap
  - groma:refreshcommand
documentation:
  - >-
    openspec/changes/archive/2026-12-23-move-footprint/specs/footprint-move/spec.md
  - openspec/changes/archive/2026-12-23-move-footprint/proposal.md
modified_files:
  - docs/conventions.md
  - docs/distribution.md
  - docs/user-guide.md
  - tools/factory/Factory.Cli/Commands/DoctorCommand.cs
  - tools/factory/Factory.Cli/Commands/FootprintCommand.cs
  - tools/factory/Factory.Cli/Commands/RefreshCommand.cs
  - tools/factory/Factory.Cli/FootprintLayout.cs
  - tools/factory/Factory.Cli/Footprints/MoveChecks.cs
  - tools/factory/Factory.Cli/Footprints/MoveOut.cs
  - tools/factory/Factory.Cli/Footprints/ProductRepo.cs
  - tools/factory/Factory.Cli/Footprints/RepoDocEdit.cs
  - tools/factory/Factory.Cli/Footprints/SkillsConfig.cs
  - tools/factory/Factory.Cli/GromaMap.cs
  - tools/factory/Factory.Cli/Program.cs
  - tools/factory/Factory.Tests/FootprintMoveTests.cs
  - tools/factory/Factory.Tests/FootprintTestBase.cs
  - tools/factory/Factory.Tests/VersionTests.cs
priority: medium
ordinal: 221000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change move-footprint. A person who wants the factory files out of a repo has to undo about fifteen steps by hand (knowledge/research/onboarding-slice-teensypilot.md, finding 1). This slice adds the command with the shortest full path: at specs the tasks and decisions are already on the workspace board, so only specs, glossary, config, playbook and map move. The two other footprints are refused as not built yet until their slices land. A local default branch can be behind the remote, as TeensyPilot was, so the move fetches first.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 End-to-end tests, with real git repos that have a remote and a second worktree, cover each scenario of Refused before anything changes, Start from the latest default branch, Branch for review, Files leaving the repo, Skills config written again and Map follows the footprint
- [x] #2 A test moves a repo with tracker: github to none and finds its tracker and project kept
- [x] #3 After the move and the merge, factory doctor and factory index --check pass in the test
- [x] #4 docs/user-guide.md §3 describes the move, docs/conventions.md §2.3 and §5.2 name the command and what it reads, and the usage text lists it
- [x] #5 The groma map has the new command (factory map .)
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-23: factory footprint <repo> none moves a repo from specs. FootprintCommand reads the arguments and orders the steps: MoveChecks (offline refusals), ProductRepo.Latest (fetch), MoveOut.CheckFiles, SkillsConfig.MayDrop (may ask), then MoveOut.Run writes: branch, workspace copies, removals, link to the map. TASK-204 adds its board step to MoveOut; TASK-205 and TASK-206 add a move in beside it. Beyond the spec it also refuses when the default branch has no openspec/, or when targets/<repo>/, the store's name or .groma is taken, and it warns about unpushed local commits and files git ignores. Tests: FootprintMoveTests, against stand-in tools; one run by hand with the real openspec, backlog and groma in a throwaway home.
<!-- SECTION:NOTES:END -->
