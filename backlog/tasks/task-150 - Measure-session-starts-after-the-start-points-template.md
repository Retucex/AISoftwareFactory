---
id: TASK-150
title: Measure session starts after the start-points template
status: Done
assignee: []
created_date: '2026-12-18T03:35:20Z'
updated_date: '2026-12-19T21:03:15Z'
labels:
  - usage-session-start
  - research
dependencies:
  - TASK-146
  - TASK-149
priority: low
ordinal: 168000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change usage-session-start. Once start-points-template has landed and 20 sessions have run since, run factory usage --starts and record the result against the TASK-141 baseline.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 a dated section in knowledge/research/session-load-audit.md compares first calls for non-task starts and doc reads against the baseline
- [x] #2 factory tasks-md usage-session-start run and factory index passes
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-19: not ready. The report is built (TASK-146). On this machine 13 sessions of this repo (12 with tool calls) have started since its own CLAUDE.md got the table (23c683e, 2026-12-18 03:25 UTC), and 2 since the template got it (aa49625, 2026-12-19 16:03 UTC); no other workspace is listed here. Run tools/factory/factory usage --starts --since 2026-12-18 once it lists 20 after 03:25 UTC. Compare with care: the audit's script and this report do not pick out shell reads in exactly the same way.

2026-12-19, later: still one short. 19 sessions have started after 2026-12-18 03:25 UTC (18 with tool calls); --since 2026-12-18 lists 21, but two of those started before 03:25. The next session makes 20.

2026-12-19: 20 sessions reached; measured in knowledge/research/session-load-audit.md (Second measurement). 4 of 5 sessions given a change by name start with factory links; backlog search went from 8% to 65% of sessions.
<!-- SECTION:NOTES:END -->
