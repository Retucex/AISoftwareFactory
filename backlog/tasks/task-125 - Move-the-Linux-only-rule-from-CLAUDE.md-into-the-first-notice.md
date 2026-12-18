---
id: TASK-125
title: Move the Linux-only rule from CLAUDE.md into the first notice
status: Done
assignee: []
created_date: '2026-12-17T22:18:07Z'
updated_date: '2026-12-18T05:56:03Z'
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
- [x] #1 knowledge/notices/ holds a notice with until: TASK-41 saying to build and test for Linux x64 and arm64 only
- [x] #2 CLAUDE.md's Release bullet describes the release workflow only
- [x] #3 a new session in this workspace shows the notice at start; factory links TASK-41 shows it
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-18: on release 0.4.0. This machine's workspace list was empty, so factory init . listed this workspace first; without that the hook prints nothing here. A live claude -p session started in the workspace quoted the notice in full, and factory links TASK-41 shows it. Archiving TASK-41 instead of finishing it would make factory index fail until the notice is changed.
<!-- SECTION:NOTES:END -->
