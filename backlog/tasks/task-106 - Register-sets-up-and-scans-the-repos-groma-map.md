---
id: TASK-106
title: Register sets up and scans the repo's groma map
status: To Do
assignee: []
created_date: '2026-12-16T21:29:42Z'
labels:
  - build
  - cli
  - groma-maps
dependencies:
  - TASK-105
documentation:
  - openspec/changes/groma-maps/specs/register/spec.md
priority: medium
ordinal: 124000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice 1 of change groma-maps. factory register creates the map at every footprint (targets/<repo>/groma via the excluded .groma symlink at none, groma/ in the repo otherwise), adds the scanners groma scanner discover recommends at the lockfile's versions, and runs the first scan. Undo the AGENTS.md groma init writes at none. Without groma, skip and say so. Put the setup in a module factory map (next slice) reuses. Update workflow.md (register) and user-guide.md.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Each register scenario has an end-to-end test with a stub groma that records its calls
- [ ] #2 At none, git status in the fixture repo is clean, including when it already tracks an AGENTS.md
- [ ] #3 A scanner the lockfile does not pin is named and not added
- [ ] #4 user-guide.md and workflow.md describe the map setup
<!-- AC:END -->
