---
id: TASK-124
title: Notices in factory links and factory view
status: Done
assignee: []
created_date: '2026-12-17T22:18:06Z'
updated_date: '2026-12-18T05:58:24Z'
labels:
  - build
  - notices
dependencies:
  - TASK-120
  - TASK-122
references:
  - groma:viewmodel
  - groma:updates
  - groma:itemcontent
  - groma:workgraph
  - groma:workloader
documentation:
  - openspec/changes/archive/2026-12-18-notices/specs/links/spec.md
  - openspec/changes/archive/2026-12-18-notices/specs/view/spec.md
priority: medium
ordinal: 142000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change notices. until: is a link both ways; the view shows notices with status and reason and switches them through factory notices.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 factory links TASK-n lists a notice whose until names it, with its effective status; factory links on the notice lists the task or change
- [x] #2 factory view lists notices with status and, when inactive, the reason
- [x] #3 the view activates and deactivates a notice by running factory notices activate|deactivate and shows a refusal
- [x] #4 tests for the link both ways; docs/user-guide.md (links and view)
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-18: a notice is an item kind of its own (ItemKind.Notice), read from its WorkDoc with the effective status. factory links --json gives an inactive one a reason field. The view runs factory notices from its own binary, not the factory on PATH, which may be a release without the command. Driven in a real terminal: list, deactivate, and the refusal on an ended notice.
<!-- SECTION:NOTES:END -->
