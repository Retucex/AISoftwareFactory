---
id: TASK-98
title: Index --review lists decisions with no change
status: Done
assignee: []
created_date: '2026-12-16T18:57:38Z'
updated_date: '2026-12-19T20:27:05Z'
labels:
  - build
  - cli
  - link-review
dependencies: []
documentation:
  - openspec/changes/archive/2026-12-17-link-review/specs/index/spec.md
priority: medium
ordinal: 116000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice 1 of change link-review. Adds factory index --review (usual checks, then candidates; candidates never change the exit code; --check lists none) and --review --json (kind, items, reason, look). First candidate: an accepted decision whose Related list names no change: and has no 'no change:' bullet. Specs: 'Review mode lists candidates', 'Review as JSON', 'Decisions with no change'.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Scenarios of the three requirements have tests (unit on the pure candidate, end-to-end on --review, --review --json and --check)
- [x] #2 conventions.md §5.1 defines the 'no change:' bullet; user-guide.md documents --review
- [x] #3 Run on this repo: each listed decision is either linked or given a 'no change:' bullet
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Adds factory index --review [--json] and the decision-with-no-change candidate; a '- no change: <why>' Related bullet dismisses it (conventions §5.1). On this repo decisions 1-12 got a no change: bullet. decision-13 stays listed on purpose: TASK-86 builds it and will need a change when promoted, so its change: entry comes then.
<!-- SECTION:FINAL_SUMMARY:END -->
