---
id: TASK-174
title: factory next works in a registered repo and outside any repo
status: Done
assignee: []
created_date: '2026-12-21T19:59:16Z'
updated_date: '2026-12-22T01:47:00Z'
labels:
  - ready-for-agent
  - build
  - next-all-repos
dependencies: []
references:
  - groma:nextcommand
  - groma:board
  - groma:repos
  - groma:workspace
  - groma:machine
documentation:
  - openspec/changes/archive/2026-12-21-next-all-repos/specs/next/spec.md
  - openspec/changes/archive/2026-12-21-next-all-repos/proposal.md
modified_files:
  - tools/factory/Factory.Cli/Commands/NextCommand.cs
  - tools/factory/Factory.Cli/Repos.cs
  - tools/factory/Factory.Cli/Program.cs
  - tools/factory/Factory.Tests/NextRepoTests.cs
  - skills/factory/SKILL.md
  - docs/user-guide.md
  - docs/conventions.md
  - docs/distribution.md
priority: medium
ordinal: 192000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change next-all-repos. The workspace instructions tell every session to resume with factory next, but in a registered repo it fails with 'no factory.yml here or above' (seen in TeensyPilot, at footprint full), and in ~ it fails too. This slice makes next find what to show from where it runs: the registered repo's own work, the default workspace outside any repo, or a pointer to factory register. A factory.yml at or above the folder still wins, and --workspace still gives the whole workspace. Start with a refactor that separates reading a board and its changes from printing them: the two later slices put several boards in one list.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 End-to-end tests cover each scenario of these requirements in the delta spec: Next in a registered repo, Next outside any repo, Next in an unregistered repo, Research warnings counted
- [x] #2 A test runs next in a registered repo at specs: it lists the workspace's tasks labelled with the repo and the changes in the repo's checkout
- [x] #3 Run in a workspace, or with --workspace from inside a registered repo, next prints what it printed before
- [x] #4 The /factory skill uses factory next in a product repo at every footprint, and no longer sends agents to backlog task list at full
- [x] #5 docs/user-guide.md says what factory next shows in a workspace, in a registered repo and outside any repo
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-21: Done. NextCommand is split into Locate (what next covers from here), Read (one board and its changes) and Print. For TASK-175 and TASK-176: Place holds one board today, so Whole() is where the repos' boards and checkouts come in; --label <repo> already selects all of a repo's own board when run in that repo.
<!-- SECTION:NOTES:END -->
