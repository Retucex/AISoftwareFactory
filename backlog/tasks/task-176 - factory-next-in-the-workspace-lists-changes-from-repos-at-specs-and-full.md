---
id: TASK-176
title: factory next in the workspace lists changes from repos at specs and full
status: To Do
assignee: []
created_date: '2026-12-21T19:59:17Z'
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
  - openspec/changes/next-all-repos/specs/next/spec.md
  - openspec/changes/next-all-repos/proposal.md
priority: medium
ordinal: 194000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change next-all-repos. The OpenSpec changes of a repo at specs or full live in its checkout, so the workspace's factory next never says that one is ready to archive or has no slices, and it is forgotten. At specs a change's slices are on the workspace's board; at full they are on the repo's own board. The commands printed for a finished change have to work for the store it is in.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 End-to-end tests on real git checkouts at specs and full cover each scenario of these requirements in the delta spec: Changes ready to archive, Changes with no slices, Label filter on changes
- [ ] #2 A test shows that a repo at specs with no checkout recorded is named as skipped, with the factory map command, and next exits 0
- [ ] #3 For a finished change in a repo's checkout, a test checks that next names the folder or option each printed command needs to act on that repo's store
- [ ] #4 docs/conventions.md §5.2 names the change folders in the checkouts of repos at specs and full among the files factory next reads
- [ ] #5 docs/user-guide.md says that next covers those changes
<!-- AC:END -->
