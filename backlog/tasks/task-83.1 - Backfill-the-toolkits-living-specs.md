---
id: TASK-83.1
title: Backfill the toolkit's living specs
status: Done
assignee: []
created_date: '2026-12-16T16:30:19Z'
updated_date: '2026-12-16T16:31:35Z'
labels:
  - build
  - docs
dependencies: []
parent_task_id: TASK-83
priority: high
ordinal: 95000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Write openspec/specs/<capability>/spec.md for what ships today: install and doctor, init and register, refresh, index, next, tasks-md, links and view. They record current behaviour, so they go straight into specs/ with no change (a backfill).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 One spec per capability, each with requirements and scenarios, passing openspec validate --specs --strict
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Ten specs in openspec/specs/ (install, doctor, init, register, refresh, index, next, tasks-md, links, view), backfilled from the docs and checked against the code; openspec validate --specs --strict passes.
<!-- SECTION:FINAL_SUMMARY:END -->
