---
id: TASK-117
title: Archiving a change updates its tasks' documentation links
status: To Do
assignee: []
created_date: '2026-12-17T19:44:42Z'
updated_date: '2026-12-18T04:40:20Z'
labels:
  - build
  - cli
dependencies: []
documentation:
  - knowledge/research/onboarding-slice-teensypilot.md
ordinal: 135000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
openspec archive moves changes/<name>/ to changes/archive/<date>-<name>/, and each slice's documentation: still points at the old path; factory index --check does not notice (onboarding finding 3).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 After a change is archived, one documented step points its tasks' documentation: links at the archive path, with no hand edits
- [ ] #2 factory index reports a task's documentation path that doesn't exist
- [ ] #3 An end-to-end test archives a change and finds no stale link
- [ ] #4 docs/workflow.md §2 says whether to archive on the change's branch or after the merge
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Seen again at full: archiving clamp-stick-pulses in TeensyPilot (PR #4) left TASK-13's link stale; fixed by hand with backlog task edit --doc. Onboarding finding 12 also asks whether archiving belongs on the change's branch before merge.
<!-- SECTION:NOTES:END -->
