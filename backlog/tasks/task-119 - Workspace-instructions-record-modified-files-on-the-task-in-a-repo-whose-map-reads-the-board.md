---
id: TASK-119
title: >-
  Workspace instructions: record modified files on the task in a repo whose map
  reads the board
status: To Do
assignee: []
created_date: '2026-12-17T21:18:51Z'
updated_date: '2026-12-17T21:23:07Z'
labels:
  - build
  - docs
  - map-work-source
dependencies: []
documentation:
  - openspec/specs/init/spec.md
priority: medium
ordinal: 137000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change map-work-source. groma pins a task through its modified-file list and exact element IDs or source paths in its references; no task here records modified files, and groma treats groma:-prefixed refs as context.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 templates/workspace/CLAUDE.md tells agents to record each changed file with backlog task edit --modified-file while working a task in a repo whose map lists the backlog work source
- [ ] #2 docs/user-guide.md and docs/conventions.md say which tasks appear on maps
- [ ] #3 this repo's CLAUDE.md says the same for the toolkit's own map
<!-- AC:END -->
