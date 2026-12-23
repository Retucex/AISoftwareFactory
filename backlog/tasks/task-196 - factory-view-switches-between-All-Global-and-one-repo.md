---
id: TASK-196
title: factory view switches between All, Global and one repo
status: In Progress
assignee: []
created_date: '2026-12-23T04:20:48Z'
updated_date: '2026-12-23T05:23:28Z'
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
  - openspec/changes/view-repo-switch/specs/view/spec.md
  - openspec/changes/global-work/specs/item-ownership/spec.md
  - openspec/changes/view-repo-switch/proposal.md
priority: medium
ordinal: 214000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change view-repo-switch. In a workspace with many repos the view mixes the items of all of them, and it fails when run inside a registered repo. This slice adds the choice, its keys, --repo and running in a registered repo, for what the workspace itself holds: its board, its knowledge docs and the stores in targets/. Boards and specs that repos keep themselves are the next slice. What factory links prints stays as it is, although it uses the same join.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 ViewModel tests cover each scenario of the requirements Choice of repo, Notices of the chosen repo, Keys for the choice, Links to a hidden repo and Hand-off to groma map
- [ ] #2 End-to-end tests cover each scenario of Choice at the start, and an unregistered repo
- [ ] #3 The help in the view lists R, [ and ], and docs/user-guide.md §6 describes the choice, the keys and --repo
- [ ] #4 The existing tests of factory links pass with their expected output unchanged
<!-- AC:END -->
