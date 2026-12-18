---
id: TASK-122
title: factory notices add, activate, deactivate and rm
status: Done
assignee: []
created_date: '2026-12-17T22:18:05Z'
updated_date: '2026-12-18T05:58:23Z'
labels:
  - build
  - notices
dependencies:
  - TASK-120
references:
  - groma:noticescommand
  - groma:notices
documentation:
  - openspec/changes/archive/2026-12-18-notices/specs/notices/spec.md
priority: medium
ordinal: 140000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change notices. Manage notices without editing files by hand; hand edits stay valid.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 add writes a notice doc from a title, a body and optional until, expires and repos; the result passes factory index
- [x] #2 activate and deactivate set status; rm deletes the file
- [x] #3 activate refuses a notice whose end condition is met, names the until or expires to change, and exits non-zero
- [x] #4 add --help says how to write a good notice (short, one instruction, an end condition); end-to-end tests; docs/user-guide.md
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-18: in NoticesCommand. add also refuses a notice that has ended already, an until that names nothing and an unregistered repo; --id names the file when the title does not. Each change rebuilds knowledge/index.md (IndexCommand.RebuildPage), since the page shows the status. TASK-124's view can run activate and deactivate and show stderr on a non-zero exit.
<!-- SECTION:NOTES:END -->
