---
id: TASK-96
title: Index reports Related entries that name nothing
status: Done
assignee: []
created_date: '2026-12-16T18:57:22Z'
updated_date: '2026-12-19T20:27:04Z'
labels:
  - build
  - cli
  - decision-change-links
dependencies: []
documentation:
  - >-
    openspec/changes/archive/2026-12-16-decision-change-links/specs/index/spec.md
priority: medium
ordinal: 114000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice 2 of change decision-change-links. A bullet in a decision's Related list whose item looks like a task ID, decision ID, change:<name>, spec:<id> or knowledge/ path and names nothing in the workspace is a warning, failing under --check. Free text, URLs, repo names and groma: references stay unchecked. Spec: requirement 'Related entries resolve'.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Typo in a change name and free text scenarios have unit tests
- [x] #2 End-to-end test: a dangling change: entry fails factory index --check
- [x] #3 user-guide.md lists the check
<!-- AC:END -->
