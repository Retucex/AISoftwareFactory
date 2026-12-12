---
id: TASK-6.6
title: Promote and slice the TeensyPilot change
status: Done
assignee: []
created_date: '2026-12-11T16:03:09Z'
updated_date: '2026-12-12T00:39:45Z'
labels:
  - build
  - ready-for-agent
dependencies:
  - TASK-6.5
documentation:
  - docs/workflow.md
parent_task_id: TASK-6
ordinal: 18000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Unless the change takes the fast lane, write the OpenSpec change in the targets/TeensyPilot store with to-spec's sections, then split it into vertical-slice tasks in the workspace backlog labelled with the change name.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Slices are on the workspace board with dependencies
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
OpenSpec change pilot2-flight-core in store teensypilot: proposal, 4 new capability specs (motor-output, attitude-control, telemetry-frame, firmware-builds), design, tasks; openspec validate --strict passes. 12 slices in the workspace backlog (TASK-1..12, labels teensypilot + pilot2-flight-core), chained, frontier = TASK-1. Idea doc set to promoted with change: key. Friction: (1) workflow.md says proposal.md uses to-spec's sections, but OpenSpec's spec-driven schema expects Why / What Changes / Capabilities / Impact, and Capabilities is the contract specs are checked against; wrote to-spec's sections plus Capabilities and Impact. (2) OpenSpec wants a tasks.md with checkboxes that apply/status parse, while the factory keeps tasks in Backlog.md; tasks.md had to mirror the Backlog IDs by hand, and the two can drift. (3) to-tickets publishes to the tracker but knows nothing of tasks.md. (4) Workspace task IDs (TASK-1..12) collide with the toolkit's own TASK-1..12, so 'TASK-6' is ambiguous across boards; a per-workspace task_prefix would fix it. (5) Brownfield has no specs, so every capability is ADDED and specs cover only what changes, as conventions §2.5 intends; that worked. (6) to-spec asks to check testing seams with the user; grilling had already settled them, so nothing to ask. (7) pio is installed only through VS Code (~/.platformio/penv/bin), not on PATH.
<!-- SECTION:NOTES:END -->
