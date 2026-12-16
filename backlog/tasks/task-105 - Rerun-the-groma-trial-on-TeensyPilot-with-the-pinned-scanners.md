---
id: TASK-105
title: Rerun the groma trial on TeensyPilot with the pinned scanners
status: To Do
assignee: []
created_date: '2026-12-16T21:29:26Z'
labels:
  - design
dependencies: []
references:
  - TASK-6.4
documentation:
  - knowledge/research/org-architecture.md
  - knowledge/research/tool-hands-on-checks.md
priority: medium
ordinal: 123000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Fast lane: research for change groma-maps, no requirement changes. Add @groma/scanner-csharp and @groma/scanner-cpp at factory.lock.yml's versions to TeensyPilot's map (targets/teensypilot/groma through the .groma symlink) and scan. Record what a populated map looks like and settle the proposal's guesses. TeensyPilot is a factory test: no hardware checks.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Map scanned with both pinned scanners; element and relationship counts recorded in tool-hands-on-checks.md
- [ ] #2 Whether groma view <id> --plain scans (writes into the map) is checked and recorded; if it does, a task is filed to fix links and view
- [ ] #3 Whether and where a map records its last scan (commit or date) is recorded, settling the proposal's staleness guess
- [ ] #4 conventions.md and org-architecture §6 say where the trial stands, and whether groma stays optional
<!-- AC:END -->
