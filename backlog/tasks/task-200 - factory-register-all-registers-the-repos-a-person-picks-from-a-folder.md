---
id: TASK-200
title: factory register --all registers the repos a person picks from a folder
status: Done
assignee: []
created_date: '2026-12-23T04:20:50Z'
updated_date: '2026-12-23T05:33:01Z'
labels:
  - ready-for-agent
  - build
  - easier-registration
dependencies:
  - TASK-199
references:
  - groma:registercommand
  - groma:repos
  - groma:program
documentation:
  - >-
    openspec/changes/archive/2026-12-23-easier-registration/specs/register/spec.md
  - openspec/changes/archive/2026-12-23-easier-registration/proposal.md
modified_files:
  - tools/factory/Factory.Cli/Commands/RegisterFolder.cs
  - tools/factory/Factory.Cli/Commands/RegisterCommand.cs
  - tools/factory/Factory.Cli/Program.cs
  - tools/factory/Factory.Tests/RegisterFolderTests.cs
  - docs/user-guide.md
  - skills/factory-register/SKILL.md
  - skills/factory-register/FOLDER.md
  - >-
    groma/systems/aisoftwarefactory/containers/factory/components/registerfolder.md
priority: medium
ordinal: 218000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change easier-registration. On a new machine with a folder of many repos, a person registers them one command at a time. Such a folder also holds other people projects, so the list starts with nothing ticked, and without a terminal the command only lists the repos unless --yes is given. It waits for --no-map so that a whole folder can be registered without maps in one go.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 End-to-end tests cover each scenario of Folder of repos registered, on a folder that also holds a workspace, a worktree, a nested repo and a repo already registered
- [x] #2 A test registers a folder with --all --yes --no-map and finds every file in the repos as before
- [x] #3 docs/user-guide.md §3 and the register skill describe registering a folder, and the usage text names --all and --yes
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
The walk, the list and the checklist are in RegisterFolder.cs; each chosen repo goes through RegisterCommand.Run, so one that fails does not stop the rest. The checklist is plain numbered lines (type numbers to tick, Enter to confirm), not a Terminal.Gui view: it needs no full screen. A repo with no origin counts as registered when its recorded checkout is the folder found. A folder that is a workspace or lies inside a git repo is refused, since repos inside another repo are left out. --all refuses --footprint specs|full, --name, --description and --tracker. Links are not followed.
<!-- SECTION:NOTES:END -->
