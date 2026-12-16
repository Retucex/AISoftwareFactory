---
id: TASK-109
title: Workspace instructions say how agents use and refresh maps
status: To Do
assignee: []
created_date: '2026-12-16T21:29:44Z'
labels:
  - build
  - docs
  - groma-maps
dependencies:
  - TASK-107
documentation:
  - openspec/changes/groma-maps/specs/init/spec.md
priority: medium
ordinal: 127000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice 4 of change groma-maps. templates/workspace/CLAUDE.md (and this repo's CLAUDE.md where it applies): query a repo's architecture with groma view <id> --plain before reading its code wholesale; name touched elements as groma: references; link changed elements from design.md; run factory map <repo> after a slice that changes the repo's structure merges. Agent-facing text follows conventions §7.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Template text added and init's test checks it
- [ ] #2 factory refresh brings it to an existing workspace (checked on personal-factory)
- [ ] #3 workflow.md says when a map is refreshed
<!-- AC:END -->
