---
id: TASK-6
title: 'First slice: brownfield, end to end on TeensyPilot'
status: In Progress
assignee: []
created_date: '2026-12-11T01:36:33Z'
updated_date: '2026-12-12T00:50:01Z'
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
Handoff (2026-12-11): 6.1-6.6 done, 6.8 interim doc in knowledge/research/brownfield-slice-teensypilot.md.
State: workspace ~/source/repos/personal-factory (local git, committed). OpenSpec change pilot2-flight-core in store teensypilot, validated. Workspace board TASK-1..12 (labels teensypilot, pilot2-flight-core); frontier TASK-1. TeensyPilot is on local branch 2.0, untouched except .groma symlink + exclude entry; pilot2.0/ untracked (owner's WIP, to be committed by workspace TASK-1).
Proposed next (owner has not confirmed): run 6.7 only for workspace TASK-1..3 via /implement in a session started as `cd ~/source/repos/personal-factory && claude --add-dir ~/source/repos/TeensyPilot` (also covers toolkit TASK-5), then stop, finish the 6.8 doc and fix the findings in one batch. Tools: eval "$(~/.local/share/factory/0.1.0/bin/factory env)"; pio at ~/.platformio/penv/bin/pio.
<!-- SECTION:NOTES:END -->
