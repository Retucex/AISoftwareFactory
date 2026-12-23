---
id: TASK-196
title: factory view switches between All, Global and one repo
status: Done
assignee: []
created_date: '2026-12-23T04:20:48Z'
updated_date: '2026-12-23T05:50:07Z'
labels:
  - ready-for-agent
  - build
  - view-repo-switch
dependencies:
  - TASK-193
  - TASK-187
references:
  - groma:viewcommand
  - groma:viewapp
  - groma:viewmodel
  - groma:workgraph
  - groma:gromahandoff
documentation:
  - openspec/changes/archive/2026-12-23-global-work/specs/item-ownership/spec.md
  - openspec/changes/archive/2026-12-23-view-repo-switch/specs/view/spec.md
  - openspec/changes/archive/2026-12-23-view-repo-switch/proposal.md
modified_files:
  - docs/user-guide.md
  - tools/factory/Factory.Cli/Commands/ViewCommand.cs
  - tools/factory/Factory.Cli/Program.cs
  - tools/factory/Factory.Cli/Tui/GromaHandOff.cs
  - tools/factory/Factory.Cli/Tui/ViewApp.cs
  - tools/factory/Factory.Cli/Tui/ViewModel.cs
  - tools/factory/Factory.Cli/Work/WorkGraph.cs
  - tools/factory/Factory.Tests/GromaHandOffTests.cs
  - tools/factory/Factory.Tests/ViewAppTests.cs
  - tools/factory/Factory.Tests/ViewModelTests.cs
  - tools/factory/Factory.Tests/WorkspaceLookupTests.cs
priority: medium
ordinal: 214000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change view-repo-switch. In a workspace with many repos the view mixes the items of all of them, and it fails when run inside a registered repo. This slice adds the choice, its keys, --repo and running in a registered repo, for what the workspace itself holds: its board, its knowledge docs and the stores in targets/. Boards and specs that repos keep themselves are the next slice. What factory links prints stays as it is, although it uses the same join.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 ViewModel tests cover each scenario of the requirements Choice of repo, Notices of the chosen repo, Keys for the choice, Links to a hidden repo and Hand-off to groma map
- [x] #2 End-to-end tests cover each scenario of Choice at the start, and an unregistered repo
- [x] #3 The help in the view lists R, [ and ], and docs/user-guide.md §6 describes the choice, the keys and --repo
- [x] #4 The existing tests of factory links pass with their expected output unchanged
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
The choice is RepoChoice (All, Global or a repo) in ViewModel; whose an item is comes from WorkGraph.OwnerOf, which applies ItemOwners once, when a choice other than All first needs it, so the first screen on All does no extra work. A link to an item of several repos keeps the chosen repo when it is one of them, else takes the first registered one; an item of a repo that is not registered shows only in All. g uses the same rule, so a task labelled with a repo now opens that repo's map. The list of registered repos comes from the docs already loaded. For TASK-197: put the repo on the WorkItem of a task or decision from a repo's own board, and pass it as board to ItemOwners in OwnerOf.
<!-- SECTION:NOTES:END -->
