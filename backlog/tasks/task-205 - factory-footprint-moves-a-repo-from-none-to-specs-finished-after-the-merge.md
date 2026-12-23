---
id: TASK-205
title: factory footprint moves a repo from none to specs, finished after the merge
status: In Progress
assignee: []
created_date: '2026-12-23T04:56:32Z'
updated_date: '2026-12-23T05:25:07Z'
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
  - openspec/changes/move-footprint/specs/footprint-move/spec.md
  - openspec/changes/move-footprint/proposal.md
priority: medium
ordinal: 223000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change move-footprint. A team that opts in later has no supported way to take its specs into the repo. Until the pull request is merged the files are not on the default branch, so the workspace stays in charge and the same command, run again, finishes the move. The workspace has to remember what was moved in between, to notice changes made meanwhile and to let the person give up.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 End-to-end tests cover each scenario of Files entering the repo and Changes made before the finish, for a move to specs
- [ ] #2 Tests cover groma block added to an existing CLAUDE.md that holds other rules, and to a repo with no such file
- [ ] #3 docs/user-guide.md §3 describes the two runs, what to do when the workspace copies changed, and how to give up; docs/conventions.md §2.3 no longer describes the move as hand work
<!-- AC:END -->
