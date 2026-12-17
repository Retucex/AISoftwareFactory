---
id: TASK-122
title: factory notices add, activate, deactivate and rm
status: To Do
assignee: []
created_date: '2026-12-17T22:18:05Z'
labels:
  - build
  - notices
dependencies:
  - TASK-120
documentation:
  - openspec/changes/notices/specs/notices/spec.md
priority: medium
ordinal: 140000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change notices. Manage notices without editing files by hand; hand edits stay valid.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 add writes a notice doc from a title, a body and optional until, expires and repos; the result passes factory index
- [ ] #2 activate and deactivate set status; rm deletes the file
- [ ] #3 activate refuses a notice whose end condition is met, names the until or expires to change, and exits non-zero
- [ ] #4 add --help says how to write a good notice (short, one instruction, an end condition); end-to-end tests; docs/user-guide.md
<!-- AC:END -->
