---
id: TASK-98
title: Index --review lists decisions with no change
status: To Do
assignee: []
created_date: '2026-12-16T18:57:38Z'
labels:
  - build
  - cli
  - link-review
dependencies: []
documentation:
  - openspec/changes/link-review/specs/index/spec.md
priority: medium
ordinal: 116000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice 1 of change link-review. Adds factory index --review (usual checks, then candidates; candidates never change the exit code; --check lists none) and --review --json (kind, items, reason, look). First candidate: an accepted decision whose Related list names no change: and has no 'no change:' bullet. Specs: 'Review mode lists candidates', 'Review as JSON', 'Decisions with no change'.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Scenarios of the three requirements have tests (unit on the pure candidate, end-to-end on --review, --review --json and --check)
- [ ] #2 conventions.md §5.1 defines the 'no change:' bullet; user-guide.md documents --review
- [ ] #3 Run on this repo: each listed decision is either linked or given a 'no change:' bullet
<!-- AC:END -->
