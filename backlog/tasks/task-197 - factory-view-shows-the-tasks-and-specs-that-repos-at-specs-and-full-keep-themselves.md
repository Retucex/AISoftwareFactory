---
id: TASK-197
title: >-
  factory view shows the tasks and specs that repos at specs and full keep
  themselves
status: Done
assignee: []
created_date: '2026-12-23T04:20:48Z'
updated_date: '2026-12-23T05:50:07Z'
labels:
  - ready-for-agent
  - build
  - view-repo-switch
dependencies:
  - TASK-196
references:
  - groma:workloader
  - groma:workgraph
  - groma:boardwatch
  - groma:elsewhere
  - groma:itemcontent
  - groma:updates
  - groma:viewmodel
documentation:
  - openspec/changes/archive/2026-12-23-view-repo-switch/specs/view/spec.md
  - openspec/changes/archive/2026-12-23-view-repo-switch/proposal.md
modified_files:
  - docs/conventions.md
  - docs/user-guide.md
  - tools/factory/Factory.Cli/Commands/NextCommand.cs
  - tools/factory/Factory.Cli/Commands/ViewCommand.cs
  - tools/factory/Factory.Cli/Repos.cs
  - tools/factory/Factory.Cli/Tui/Updates.cs
  - tools/factory/Factory.Cli/Tui/ViewApp.cs
  - tools/factory/Factory.Cli/Tui/ViewModel.cs
  - tools/factory/Factory.Cli/Work/BoardWatch.cs
  - tools/factory/Factory.Cli/Work/ItemContent.cs
  - tools/factory/Factory.Cli/Work/MapElements.cs
  - tools/factory/Factory.Cli/Work/WorkGraph.cs
  - tools/factory/Factory.Cli/Work/WorkLoader.cs
  - tools/factory/Factory.Tests/ElsewhereTests.cs
  - tools/factory/Factory.Tests/ViewAppTests.cs
  - groma/systems/aisoftwarefactory/containers/factory/components/workreader.md
  - tools/factory/Factory.Cli/Work/WorkReader.cs
  - tools/factory/Factory.Tests/ViewReposTests.cs
priority: medium
ordinal: 215000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change view-repo-switch. The view reads one board and looks for a repo store only in targets/, so choosing a repo at full shows none of its own tasks, decisions, changes or specs. This slice reads them from the checkout, keeps them live, and runs each update on the board or store that holds the item. Two boards can both have a TASK-1. Each repo at full adds a board to read, so the first screen must not wait for the other repos.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Tests on a workspace with real git checkouts at none, specs and full cover each scenario of Boards and stores of the repos, Updates through the tools, and Live and parallel work
- [x] #2 A test shows that the first screen is drawn before the boards of the other repos have been read
- [x] #3 The view timing of the speed workflow stays within its margin, or the owner has accepted the difference
- [x] #4 docs/user-guide.md §6 and docs/conventions.md §5.2 say which boards and stores the view reads
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-23: `WorkReader` reads the workspace first and adds the repos at specs and full after the first screen and its item's text (at once when the chosen repo waits for it, after 1 s at the latest). Items of a checkout carry `Repo` and `Checkout`; links, text, updates and badges use the item's own board. `factory links` still reads the workspace only. Speed against the reference 6a19183 (3 runs, in turn): first screen 181 vs 182 ms, first item 498 vs 500 ms, reload 514 vs 548 ms; no step over the margin. In a workspace with two repos at full and one at specs: first screen 183 vs 179 ms, first item 504 vs 476 ms, the repos' items in at 785 ms.
<!-- SECTION:NOTES:END -->
