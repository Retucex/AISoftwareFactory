---
id: TASK-123
title: factory index checks notices
status: To Do
assignee: []
created_date: '2026-12-17T22:18:06Z'
labels:
  - build
  - notices
dependencies:
  - TASK-120
references:
  - groma:indexcommand
  - groma:linkreview
documentation:
  - openspec/changes/notices/specs/index/spec.md
priority: medium
ordinal: 141000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change notices. Index fails on a broken until and warns on long, too many and inactive notices; review leaves notices out of uncited docs.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 a notice whose until names no task or change fails index, naming both
- [ ] #2 warnings, never failures even with --check: body over 300 characters, more than 10 active notices, each inactive notice as safe to delete; index deletes nothing
- [ ] #3 review does not list notices as uncited docs
- [ ] #4 end-to-end tests on fixture workspaces
<!-- AC:END -->
