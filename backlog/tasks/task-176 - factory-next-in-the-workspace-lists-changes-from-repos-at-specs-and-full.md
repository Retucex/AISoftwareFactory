---
id: TASK-176
title: factory next in the workspace lists changes from repos at specs and full
status: Done
assignee: []
created_date: '2026-12-21T19:59:17Z'
updated_date: '2026-12-22T01:47:00Z'
labels:
  - ready-for-agent
  - build
  - next-all-repos
dependencies:
  - TASK-175
references:
  - groma:nextcommand
  - groma:linkcheck
  - groma:repos
documentation:
  - openspec/changes/archive/2026-12-21-next-all-repos/specs/next/spec.md
  - openspec/changes/archive/2026-12-21-next-all-repos/proposal.md
modified_files:
  - tools/factory/Factory.Cli/Commands/NextCommand.cs
  - tools/factory/Factory.Tests/NextBoardsTests.cs
  - docs/user-guide.md
  - docs/conventions.md
priority: medium
ordinal: 194000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change next-all-repos. The OpenSpec changes of a repo at specs or full live in its checkout, so the workspace's factory next never says that one is ready to archive or has no slices, and it is forgotten. At specs a change's slices are on the workspace's board; at full they are on the repo's own board. The commands printed for a finished change have to work for the store it is in.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 End-to-end tests on real git checkouts at specs and full cover each scenario of these requirements in the delta spec: Changes ready to archive, Changes with no slices, Label filter on changes
- [x] #2 A test shows that a repo at specs with no checkout recorded is named as skipped, with the factory map command, and next exits 0
- [x] #3 For a finished change in a repo's checkout, a test checks that next names the folder or option each printed command needs to act on that repo's store
- [x] #4 docs/conventions.md §5.2 names the change folders in the checkouts of repos at specs and full among the files factory next reads
- [x] #5 docs/user-guide.md says that next covers those changes
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-21: Done. NextCommand.FromRepos reads the board (at full) and the changes (at specs and full) of each repo's checkout. The speed workflow failed on the TASK-175 push (next +16%, 45 to 53 ms, runs overlapping); --check --only next with this slice gave +5% (22 to 23 ms) on the owner's machine, so it was taken as noise.
<!-- SECTION:NOTES:END -->
