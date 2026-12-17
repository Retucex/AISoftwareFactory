---
id: TASK-114
title: factory tasks-md reads the repo's own board at footprint full
status: Done
assignee: []
created_date: '2026-12-17T19:39:49Z'
updated_date: '2026-12-17T19:40:51Z'
labels:
  - build
  - cli
dependencies: []
references:
  - groma:tasksmdcommand
ordinal: 132000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Run from a product repo registered at footprint full, tasks-md loads the workspace's backlog/ instead of the repo's, so it finds no slices (found in TASK-12 on TeensyPilot). The tracker doc at full says to run it from the repo root. Restores specified behaviour; no requirement changes.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Run from a repo at footprint full, tasks-md reads the repo's backlog/ and writes the repo's change's tasks.md
- [x] #2 Footprint none and specs behave as before
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Locate returns the repo as the board when its registration says footprint full; TasksMdRepoTests covers full and specs. Found in TASK-12.
<!-- SECTION:FINAL_SUMMARY:END -->
