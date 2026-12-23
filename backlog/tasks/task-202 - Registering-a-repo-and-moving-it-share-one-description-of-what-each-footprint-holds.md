---
id: TASK-202
title: >-
  Registering a repo and moving it share one description of what each footprint
  holds
status: In Progress
assignee: []
created_date: '2026-12-23T04:56:30Z'
updated_date: '2026-12-23T05:04:41Z'
labels:
  - ready-for-agent
  - build
  - move-footprint
dependencies:
  - TASK-199
references:
  - groma:registercommand
  - groma:refreshcommand
  - groma:gromamap
documentation:
  - openspec/changes/move-footprint/specs/footprint-move/spec.md
  - openspec/changes/move-footprint/proposal.md
priority: medium
ordinal: 220000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change move-footprint: groundwork, no behaviour changes. What each footprint holds, and where, is spelled out inside factory register: its branches for none, specs and full, the skills docs, the repo doc text, the store entry and the map. A move needs the same knowledge in both directions, and a second copy would drift. It waits for TASK-199, which changes the same code for --no-map.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 The existing tests of factory register and factory refresh pass with their expected output unchanged
- [ ] #2 For a repo and a footprint, one place in the code gives the files the factory writes there with their text, and register and refresh use it
- [ ] #3 A unit test covers what it gives for each of none, specs and full, and for a repo with a team tracker
- [ ] #4 The groma map has any new file (factory map .)
<!-- AC:END -->
