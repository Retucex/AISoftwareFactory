---
id: TASK-205
title: factory footprint moves a repo from none to specs, finished after the merge
status: Done
assignee: []
created_date: '2026-12-23T04:56:32Z'
updated_date: '2026-12-23T20:55:47Z'
labels:
  - ready-for-agent
  - build
  - move-footprint
dependencies:
  - TASK-203
references:
  - groma:repos
  - groma:gromamap
documentation:
  - >-
    openspec/changes/archive/2026-12-23-move-footprint/specs/footprint-move/spec.md
  - openspec/changes/archive/2026-12-23-move-footprint/proposal.md
modified_files:
  - docs/conventions.md
  - docs/user-guide.md
  - tools/factory/Factory.Cli/Commands/FootprintCommand.cs
  - tools/factory/Factory.Cli/Commands/RegisterCommand.cs
  - tools/factory/Factory.Cli/Footprints/MoveChecks.cs
  - tools/factory/Factory.Cli/Footprints/ProductRepo.cs
  - tools/factory/Factory.Cli/Footprints/SkillsConfig.cs
  - tools/factory/Factory.Cli/GromaMap.cs
  - tools/factory/Factory.Cli/Program.cs
  - tools/factory/Factory.Cli/Rendered.cs
  - tools/factory/Factory.Tests/FootprintTestBase.cs
  - tools/factory/Factory.Tests/RepoTestBase.cs
  - tools/factory/Factory.Cli/Footprints/MoveIn.cs
  - tools/factory/Factory.Cli/Footprints/PreparedMove.cs
  - tools/factory/Factory.Tests/FootprintMoveInTests.cs
priority: medium
ordinal: 223000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change move-footprint. A team that opts in later has no supported way to take its specs into the repo. Until the pull request is merged the files are not on the default branch, so the workspace stays in charge and the same command, run again, finishes the move. The workspace has to remember what was moved in between, to notice changes made meanwhile and to let the person give up.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 End-to-end tests cover each scenario of Files entering the repo and Changes made before the finish, for a move to specs
- [x] #2 Tests cover groma block added to an existing CLAUDE.md that holds other rules, and to a repo with no such file
- [x] #3 docs/user-guide.md §3 describes the two runs, what to do when the workspace copies changed, and how to give up; docs/conventions.md §2.3 no longer describes the move as hand work
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
MoveIn (Prepare, Finish, Drop) beside MoveOut. The state is .factory/moves/<repo> (PreparedMove): kind-value lines; a copy line may name any workspace file, so TASK-206 can add tasks and decisions to the changed-since check and new kinds for old and new numbers. groma refuses a repo with both groma/ and .groma, so the link is set aside while groma init adds its block, and goes at the finish. --yes only covers changes made after the first run, never edited skills' config. Also run by hand with the real openspec, groma and git in a scratch home.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
factory footprint moves a repo from none to specs in two runs: a branch in the repo while the workspace stays in charge, then, after the merge, the footprint is set and the workspace's copies go. Giving the present footprint drops a prepared move.
<!-- SECTION:FINAL_SUMMARY:END -->
