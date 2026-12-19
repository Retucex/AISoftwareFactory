---
id: TASK-164
title: Remove the factory's automaticUpdates write once groma has a command for it
status: To Do
assignee: []
created_date: '2026-12-19T20:35:36Z'
labels:
  - build
  - cli
dependencies:
  - TASK-112
references:
  - groma:gromamap
documentation:
  - docs/conventions.md
priority: low
ordinal: 182000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
decision-15 lets the factory write automaticUpdates: false into a groma map's config.json because only groma's interactive Plugins screen sets it. TASK-112 asks groma for a command. When a pinned groma release has one, use it and retire the one write to a tool's file (conventions §5.2). This changes the register and map specs, so it needs an OpenSpec change.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 factory register and factory map turn the updates off through groma's own command, and no code writes a map's config.json
- [ ] #2 conventions §5.2 no longer lists the write, and decision-15 is superseded or says it is retired
<!-- AC:END -->
