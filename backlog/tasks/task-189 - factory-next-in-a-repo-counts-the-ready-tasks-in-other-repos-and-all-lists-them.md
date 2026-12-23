---
id: TASK-189
title: >-
  factory next in a repo counts the ready tasks in other repos, and --all lists
  them
status: Done
assignee: []
created_date: '2026-12-22T20:41:17Z'
updated_date: '2026-12-23T05:32:59Z'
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
  - openspec/changes/archive/2026-12-23-work-from-any-folder/specs/next/spec.md
  - openspec/changes/archive/2026-12-23-work-from-any-folder/proposal.md
modified_files:
  - docs/conventions.md
  - docs/user-guide.md
  - skills/factory/SKILL.md
  - tools/factory/Factory.Cli/Commands/NextCommand.cs
  - tools/factory/Factory.Cli/Program.cs
  - tools/factory/Factory.Tests/NextRepoTests.cs
priority: medium
ordinal: 207000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change work-from-any-folder. In a registered repo, next lists that repo's work only, so someone who finishes there is not told that other repos have work ready, and must know the workspace's path to see it. The count needs the workspace's board and the board of each other repo at full, which next does not read in a repo today; it runs at every session start, so watch its time.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 End-to-end tests cover each scenario of these requirements in the delta spec: Work in other repos counted, Next in a registered repo
- [x] #2 docs/conventions.md §5.2 names the boards next now reads in a registered repo
- [x] #3 docs/user-guide.md describes the count and --all
- [x] #4 A note gives the median time of next in a repo before and after, on the same machine
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-23: Built. In a registered repo next ends with the number of ready tasks in the workspace's other repos: on the boards of those at full, and on the workspace's board labelled with their names. Boards are read side by side with the repo's own; one that cannot be read is left out of the number, and --all names it. With --label the number counts that label only. --all names the workspace first, since its commands run there. The closing line is composed in NextCommand.Elsewhere, where TASK-194 adds the global tasks.

Time of next in a repo at full, AOT builds before and after, 200 interleaved runs each, on a busy machine (load about 20). Workspace with three repos at full, each board a copy of this repo's (223 tasks), so four boards read in place of one: median 14.2 ms before, 22.6 ms after (CPU 14.6 and 39.7 ms); the speed check's reference for next is 40 ms. Real workspace whose only repo is the one next runs in: 7.7 ms before and after (CPU 8.2 and 8.4 ms).
<!-- SECTION:NOTES:END -->
