---
id: TASK-83.2
title: Promote the openspec-checks change
status: To Do
assignee: []
created_date: '2026-12-16T16:30:20Z'
labels:
  - build
dependencies:
  - TASK-83.1
parent_task_id: TASK-83
priority: high
ordinal: 96000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Write openspec/changes/openspec-checks: proposal (Why, What Changes, Capabilities, Impact) and delta specs for index (validate each store; report changes whose slices are done but not archived) and the agent instructions (fast-lane test). Slice it into tasks labelled openspec-checks, then run factory tasks-md openspec-checks.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 openspec validate openspec-checks --strict passes
- [ ] #2 Slices exist, labelled openspec-checks, and tasks.md is generated
<!-- AC:END -->
