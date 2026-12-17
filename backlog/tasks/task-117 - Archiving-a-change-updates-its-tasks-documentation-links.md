---
id: TASK-117
title: Archiving a change updates its tasks' documentation links
status: To Do
assignee: []
created_date: '2026-12-17T19:44:42Z'
updated_date: '2026-12-17T19:47:51Z'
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

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Seen again at full: archiving clamp-stick-pulses in TeensyPilot (PR #4) left TASK-13's link stale; fixed by hand with backlog task edit --doc. Onboarding finding 12 also asks whether archiving belongs on the change's branch before merge.
<!-- SECTION:NOTES:END -->
