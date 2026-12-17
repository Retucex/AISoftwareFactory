---
id: TASK-125
title: Move the Linux-only rule from CLAUDE.md into the first notice
status: To Do
assignee: []
created_date: '2026-12-17T22:18:07Z'
labels:
  - docs
  - notices
dependencies:
  - TASK-121
  - TASK-123
priority: medium
ordinal: 143000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change notices. The rule that started this: the Release bullet in CLAUDE.md says macOS and Windows are paused until TASK-41. Needs a release holding the notices change, since the hook runs from the installed release.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 knowledge/notices/ holds a notice with until: TASK-41 saying to build and test for Linux x64 and arm64 only
- [ ] #2 CLAUDE.md's Release bullet describes the release workflow only
- [ ] #3 a new session in this workspace shows the notice at start; factory links TASK-41 shows it
<!-- AC:END -->
