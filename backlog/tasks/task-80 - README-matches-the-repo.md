---
id: TASK-80
title: README matches the repo
status: Done
assignee: []
created_date: '2026-12-15T22:51:01Z'
updated_date: '2026-12-16T17:03:17Z'
labels:
  - docs
dependencies: []
priority: medium
ordinal: 88000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
The layout lists skills/, agents/, prompts/ and bridges/, which do not exist, and Status still says early bootstrap. Bring layout and status in line with the repo, marking planned folders as planned. See knowledge/research/holistic-gap-review.md §1, §7.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Every folder the README layout lists exists or is marked planned with its task
- [x] #2 Status says what works today and links the user guide's What works today table
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
README layout now lists only folders that exist plus skills/ and bridges/ marked planned with their tasks; agents/ and prompts/ dropped (no task behind them); root config files added. Status gives version 0.2.1, what works, what is planned, and links the user guide's What works today table. Also bumped the user guide's stale 0.1.1 references to 0.2.1.
<!-- SECTION:FINAL_SUMMARY:END -->
