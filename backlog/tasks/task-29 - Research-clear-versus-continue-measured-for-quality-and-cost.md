---
id: TASK-29
title: 'Research: clear versus continue, measured for quality and cost'
status: To Do
assignee: []
created_date: '2026-12-12T02:02:14Z'
labels:
  - research
  - benchmark
dependencies:
  - TASK-28
documentation:
  - knowledge/research/benchmarking-token-usage.md
priority: low
ordinal: 37000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
TASK-25 found from replayed logs that clearing mid-session saves 1-2% of cost on Opus 5.5 (0.05x cache reads), 8-9% at 0.1x, and that resuming after cache expiry is the big avoidable cost. The re-read cost after a clear and the quality effect were assumed. Run the benchmark both ways (one session across tasks vs a fresh context per task) and update the workflow.md guidance.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Both ways run with repeats on the benchmark
- [ ] #2 workflow.md guidance on clearing confirmed or corrected
<!-- AC:END -->
