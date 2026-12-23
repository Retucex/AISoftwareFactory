---
id: TASK-208
title: >-
  factory footprint names the lines of the repo doc that still describe the old
  footprint
status: To Do
assignee: []
created_date: '2026-12-23T20:27:51Z'
updated_date: '2026-12-23T20:55:47Z'
labels:
  - build
  - ready-for-agent
dependencies: []
references:
  - TASK-207
documentation:
  - >-
    openspec/changes/archive/2026-12-23-move-footprint/specs/footprint-move/spec.md
priority: low
ordinal: 226000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Fast lane: restores specified behaviour, no requirement changes. The footprint-move spec says the repo doc says where the files are after a move. In the rehearsal of TASK-207 (full to none, on copies, 2026-12-23) the command set `footprint: none` and rewrote the sentence under How to get context. It left, without a warning, the person's own `description: ... at footprint full` (which knowledge/index.md repeats) and a list below that sentence saying that specs, map and tasks are at the repo root. A session that reads the index or the doc is then sent to files that are gone.

Those lines are the person's own words, so the command names them rather than rewriting them.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 After a move, each line of the repo doc, its description included, that still names the old footprint or a place the files left is named in a warning, and a test covers it
- [ ] #2 A repo doc with no such line gives no warning
<!-- AC:END -->
