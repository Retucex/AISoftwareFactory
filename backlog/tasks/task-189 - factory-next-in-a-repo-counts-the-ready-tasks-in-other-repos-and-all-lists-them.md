---
id: TASK-189
title: >-
  factory next in a repo counts the ready tasks in other repos, and --all lists
  them
status: In Progress
assignee: []
created_date: '2026-12-22T20:41:17Z'
updated_date: '2026-12-23T05:19:40Z'
labels:
  - ready-for-agent
  - build
  - work-from-any-folder
dependencies:
  - TASK-188
references:
  - groma:nextcommand
  - groma:board
  - groma:repos
documentation:
  - openspec/changes/work-from-any-folder/specs/next/spec.md
  - openspec/changes/work-from-any-folder/proposal.md
priority: medium
ordinal: 207000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change work-from-any-folder. In a registered repo, next lists that repo's work only, so someone who finishes there is not told that other repos have work ready, and must know the workspace's path to see it. The count needs the workspace's board and the board of each other repo at full, which next does not read in a repo today; it runs at every session start, so watch its time.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 End-to-end tests cover each scenario of these requirements in the delta spec: Work in other repos counted, Next in a registered repo
- [ ] #2 docs/conventions.md §5.2 names the boards next now reads in a registered repo
- [ ] #3 docs/user-guide.md describes the count and --all
- [ ] #4 A note gives the median time of next in a repo before and after, on the same machine
<!-- AC:END -->
