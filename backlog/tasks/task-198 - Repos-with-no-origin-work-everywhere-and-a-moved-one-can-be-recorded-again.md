---
id: TASK-198
title: Repos with no origin work everywhere, and a moved one can be recorded again
status: Done
assignee: []
created_date: '2026-12-23T04:20:49Z'
updated_date: '2026-12-23T05:33:01Z'
labels:
  - ready-for-agent
  - build
  - easier-registration
dependencies:
  - TASK-187
  - TASK-191
references:
  - groma:repos
  - groma:machine
  - groma:registercommand
  - groma:hookcommand
  - groma:noticescommand
  - groma:nextcommand
  - groma:indexcommand
  - groma:mapcommand
  - groma:tasksmdcommand
documentation:
  - >-
    openspec/changes/archive/2026-12-23-easier-registration/specs/repo-lookup/spec.md
  - openspec/changes/archive/2026-12-23-easier-registration/specs/hook/spec.md
  - >-
    openspec/changes/archive/2026-12-23-easier-registration/specs/register/spec.md
  - openspec/changes/archive/2026-12-23-easier-registration/specs/map/spec.md
  - openspec/changes/archive/2026-12-23-easier-registration/specs/index/spec.md
  - openspec/changes/archive/2026-12-23-easier-registration/proposal.md
modified_files:
  - docs/conventions.md
  - docs/distribution.md
  - docs/user-guide.md
  - skills/factory-register/SKILL.md
  - tools/factory/Factory.Cli/Backlog/RepoBoards.cs
  - tools/factory/Factory.Cli/Commands/HookCommand.cs
  - tools/factory/Factory.Cli/Commands/IndexCommand.cs
  - tools/factory/Factory.Cli/Commands/LinksCommand.cs
  - tools/factory/Factory.Cli/Commands/MapCommand.cs
  - tools/factory/Factory.Cli/Commands/NextCommand.cs
  - tools/factory/Factory.Cli/Commands/NoticesCommand.cs
  - tools/factory/Factory.Cli/Commands/RegisterCommand.cs
  - tools/factory/Factory.Cli/Commands/RegisterFolder.cs
  - tools/factory/Factory.Cli/Commands/TasksMdCommand.cs
  - tools/factory/Factory.Cli/Commands/WorkCommand.cs
  - tools/factory/Factory.Cli/Machine.cs
  - tools/factory/Factory.Cli/Program.cs
  - tools/factory/Factory.Cli/Repos.cs
  - tools/factory/Factory.Cli/Workspace.cs
  - tools/factory/Factory.Tests/LocalRepoTests.cs
priority: medium
ordinal: 216000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change easier-registration, building point 4 of decision-23. A repo with no origin registers, but then factory next says it is unregistered and the hooks and the guard ignore it, because repos are found by their origin URL only. This slice finds them by the checkout recorded on the machine, worktrees included, in one lookup that the hooks, the guard and every command share. When the folder moves, factory register <path> --name <repo> records the new path. It waits for TASK-187 and TASK-191, which change where commands and hooks look for the workspace.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 End-to-end tests with real git repos (one with no origin, a worktree of it, and one moved) cover each scenario of the repo-lookup and hook deltas
- [x] #2 End-to-end tests cover each scenario of Checkout recorded again, Nothing overwritten, Repo found by name or checkout, and Gained origin reported
- [x] #3 docs/user-guide.md §3, docs/conventions.md §2.3, docs/distribution.md §5 and the register skill say how a repo with no origin is found and what to do when it moves
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Repos.Here(dir) gives the git repo a folder is in and Repos.Find(repo) its registration: by origin, else by the recorded checkout, compared by git's common folder read from files, so worktrees match and the hooks start no extra program. Hooks, guard, next, notices, links, index, work, map, tasks-md, relink and register --all use them. register --name on a registered repo only records the checkout (RecordAgain). The register check for an already registered repo now treats the SSH and HTTPS forms as equal. A repo that gained an origin is found only once resource: is set; index, next and register name the URL. Tests: LocalRepoTests.
<!-- SECTION:NOTES:END -->
