---
id: TASK-197
title: >-
  factory view shows the tasks and specs that repos at specs and full keep
  themselves
status: In Progress
assignee: []
created_date: '2026-12-23T04:20:48Z'
updated_date: '2026-12-23T05:32:38Z'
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
  - openspec/changes/view-repo-switch/specs/view/spec.md
  - openspec/changes/view-repo-switch/proposal.md
priority: medium
ordinal: 215000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change view-repo-switch. The view reads one board and looks for a repo store only in targets/, so choosing a repo at full shows none of its own tasks, decisions, changes or specs. This slice reads them from the checkout, keeps them live, and runs each update on the board or store that holds the item. Two boards can both have a TASK-1. Each repo at full adds a board to read, so the first screen must not wait for the other repos.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Tests on a workspace with real git checkouts at none, specs and full cover each scenario of Boards and stores of the repos, Updates through the tools, and Live and parallel work
- [ ] #2 A test shows that the first screen is drawn before the boards of the other repos have been read
- [ ] #3 The view timing of the speed workflow stays within its margin, or the owner has accepted the difference
- [ ] #4 docs/user-guide.md §6 and docs/conventions.md §5.2 say which boards and stores the view reads
<!-- AC:END -->
