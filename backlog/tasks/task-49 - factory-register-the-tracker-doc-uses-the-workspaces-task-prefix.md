---
id: TASK-49
title: 'factory register: the tracker doc uses the workspace''s task prefix'
status: Done
assignee: []
created_date: '2026-12-14T19:35:01Z'
updated_date: '2026-12-15T17:24:33Z'
labels:
  - build
dependencies: []
priority: medium
ordinal: 57000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
factory init gives a workspace a task prefix (personal-factory -> pf), but register's tracker doc (templates/agents/issue-tracker-backlog.md) always says TASK-<n> and accepts TASK-7. Read the prefix from backlog/config.yml (task_prefix) when filling the template. Found finishing TASK-6.7 (knowledge/research/brownfield-slice-teensypilot.md, finding 9).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 register fills the tracker doc's ID examples with the workspace's prefix
- [x] #2 A test covers a workspace with a non-default prefix
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
register fills the tracker doc's ID examples from the board's task_prefix (workspace board at none, repo board at full; default task). Template gains <PREFIX>/<prefix> placeholders. Tests cover a pf workspace and a full repo that must not inherit it; the register stubs now answer the index's list calls.
<!-- SECTION:FINAL_SUMMARY:END -->
