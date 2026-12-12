---
id: TASK-6
title: 'First slice: brownfield, end to end on TeensyPilot'
status: In Progress
assignee: []
created_date: '2026-12-11T01:36:33Z'
updated_date: '2026-12-12T01:33:31Z'
labels:
  - build
  - ready-for-human
dependencies:
  - TASK-1
  - TASK-2
  - TASK-3
documentation:
  - docs/conventions.md
priority: high
ordinal: 6000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Register TeensyPilot (github.com/Retucex/TeensyPilot, an existing C# solution with no factory files) at footprint none in a personal workspace, take one change from idea to merged PR, and record what broke in a knowledge doc.
<!-- SECTION:DESCRIPTION:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Handoff (2026-12-11, second): 6.1-6.6 and 6.8 done; 6.7 In Progress, paused on purpose after workspace TASK-1 to 3.
State: workspace ~/source/repos/personal-factory (local git, committed). OpenSpec change pilot2-flight-core in store teensypilot. TeensyPilot branch 2.0 has local commits 04a579f, 3f27e6f, 8b2a61b (pilot2.0 baseline, build profiles, flight_core); nothing pushed, no PR, no factory files tracked (.groma excluded). Workspace frontier: TASK-4 (per-axis PID).
Findings: knowledge/research/brownfield-slice-teensypilot.md (findings 1-8, Fix tasks table). Fix tasks: TASK-13 (session start folder, do first; settles TASK-5 and feeds TASK-17), TASK-15 to 17 (decisions), TASK-19 to 23 (build), plus existing TASK-8 and TASK-14. TASK-18 archived (owner: too specific).
Next: run the fix batch, then finish 6.7 on the fixed toolkit: rest of the workspace frontier, then open the PR and merge only with the owner's go-ahead. Start build sessions as: cd ~/source/repos/personal-factory && claude --add-dir ~/source/repos/TeensyPilot (unless TASK-13 changes this).
Scope rule from the owner: keep TeensyPilot-specific follow-ups on the workspace board, not in the toolkit.
Tools: eval "$(~/.local/share/factory/0.1.0/bin/factory env)" before each backlog/factory command; pio at ~/.platformio/penv/bin/pio.
<!-- SECTION:NOTES:END -->
