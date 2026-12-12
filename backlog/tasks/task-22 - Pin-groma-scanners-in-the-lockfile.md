---
id: TASK-22
title: Pin groma scanners in the lockfile
status: To Do
assignee: []
created_date: '2026-12-12T01:28:03Z'
labels:
  - build
dependencies: []
documentation:
  - knowledge/research/brownfield-slice-teensypilot.md
priority: low
ordinal: 30000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
groma scan made an empty map because no scanner was installed, and the agent could not install @groma/scanner-csharp because the lockfile does not pin it (brownfield finding 7). Pin the scanners the toolkit supports; note that .ino files are seen by none.
<!-- SECTION:DESCRIPTION:END -->
