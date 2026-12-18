---
id: TASK-123
title: factory index checks notices
status: Done
assignee: []
created_date: '2026-12-17T22:18:06Z'
updated_date: '2026-12-18T05:58:23Z'
labels:
  - build
  - notices
dependencies:
  - TASK-120
references:
  - groma:indexcommand
  - groma:linkreview
  - groma:notices
documentation:
  - openspec/changes/archive/2026-12-18-notices/specs/index/spec.md
priority: medium
ordinal: 141000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change notices. Index fails on a broken until and warns on long, too many and inactive notices; review leaves notices out of uncited docs.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 a notice whose until names no task or change fails index, naming both
- [x] #2 warnings, never failures even with --check: body over 300 characters, more than 10 active notices, each inactive notice as safe to delete; index deletes nothing
- [x] #3 review does not list notices as uncited docs
- [x] #4 end-to-end tests on fixture workspaces
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-18: Notices.Run, called by factory index. It reads the board and change folders from disk, like the session hook, so it works without backlog and openspec on PATH. An until naming an archived (dropped) task fails too: it can never be Done. An inactive notice gets only the safe-to-delete warning, not the length one.
<!-- SECTION:NOTES:END -->
