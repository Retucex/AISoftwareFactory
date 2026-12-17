---
id: TASK-117
title: Archiving a change updates its tasks' documentation links
status: To Do
assignee: []
created_date: '2026-12-17T19:44:42Z'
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
