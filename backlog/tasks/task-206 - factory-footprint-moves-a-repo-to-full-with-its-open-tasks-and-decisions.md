---
id: TASK-206
title: factory footprint moves a repo to full, with its open tasks and decisions
status: In Progress
assignee: []
created_date: '2026-12-23T04:56:33Z'
updated_date: '2026-12-23T05:42:49Z'
labels:
  - ready-for-agent
  - build
  - move-footprint
dependencies:
  - TASK-204
  - TASK-205
references:
  - groma:repos
  - groma:registercommand
documentation:
  - openspec/changes/move-footprint/specs/footprint-move/spec.md
  - openspec/changes/move-footprint/proposal.md
priority: medium
ordinal: 224000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change move-footprint. A team that uses the factory day to day wants its board in the repo. This joins the board move of the slice out of full with the two runs of the slice to specs, in the other direction: the repo gets a board with its own prefix, and the workspace originals are archived when the move is finished. A task can carry the labels of two repos, and a repo whose tasks are in the team tracker cannot be at full.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 End-to-end tests cover the scenarios Specs to full, Task of two repos and GitHub Issues, and the scenarios of Files entering the repo and Changes made before the finish for tasks and decisions
- [ ] #2 A test moves a repo none to full to none and finds its open tasks, decisions and specs with the same text, apart from the numbers
- [ ] #3 docs/user-guide.md §3 and docs/workflow.md §9 describe the move to full
<!-- AC:END -->
