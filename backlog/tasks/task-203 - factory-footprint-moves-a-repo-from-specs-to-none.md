---
id: TASK-203
title: factory footprint moves a repo from specs to none
status: In Progress
assignee: []
created_date: '2026-12-23T04:56:31Z'
updated_date: '2026-12-23T05:12:47Z'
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
  - openspec/changes/move-footprint/specs/footprint-move/spec.md
  - openspec/changes/move-footprint/proposal.md
priority: medium
ordinal: 221000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change move-footprint. A person who wants the factory files out of a repo has to undo about fifteen steps by hand (knowledge/research/onboarding-slice-teensypilot.md, finding 1). This slice adds the command with the shortest full path: at specs the tasks and decisions are already on the workspace board, so only specs, glossary, config, playbook and map move. The two other footprints are refused as not built yet until their slices land. A local default branch can be behind the remote, as TeensyPilot was, so the move fetches first.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 End-to-end tests, with real git repos that have a remote and a second worktree, cover each scenario of Refused before anything changes, Start from the latest default branch, Branch for review, Files leaving the repo, Skills config written again and Map follows the footprint
- [ ] #2 A test moves a repo with tracker: github to none and finds its tracker and project kept
- [ ] #3 After the move and the merge, factory doctor and factory index --check pass in the test
- [ ] #4 docs/user-guide.md §3 describes the move, docs/conventions.md §2.3 and §5.2 name the command and what it reads, and the usage text lists it
- [ ] #5 The groma map has the new command (factory map .)
<!-- AC:END -->
