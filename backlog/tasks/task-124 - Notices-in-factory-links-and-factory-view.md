---
id: TASK-124
title: Notices in factory links and factory view
status: To Do
assignee: []
created_date: '2026-12-17T22:18:06Z'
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
documentation:
  - openspec/changes/notices/specs/links/spec.md
  - openspec/changes/notices/specs/view/spec.md
priority: medium
ordinal: 142000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change notices. until: is a link both ways; the view shows notices with status and reason and switches them through factory notices.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 factory links TASK-n lists a notice whose until names it, with its effective status; factory links on the notice lists the task or change
- [ ] #2 factory view lists notices with status and, when inactive, the reason
- [ ] #3 the view activates and deactivates a notice by running factory notices activate|deactivate and shows a refusal
- [ ] #4 tests for the link both ways; docs/user-guide.md (links and view)
<!-- AC:END -->
