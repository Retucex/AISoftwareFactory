---
id: TASK-112
title: >-
  Ask groma upstream: a command for automaticUpdates, and one parse error
  empties a cpp scan
status: To Do
assignee: []
created_date: '2026-12-16T21:36:27Z'
updated_date: '2026-12-19T20:35:49Z'
labels:
  - ready-for-human
dependencies: []
references:
  - TASK-105
  - knowledge/questions/groma-turn-off-scanner-updates.md
  - knowledge/questions/groma-cpp-scan-one-bad-file.md
ordinal: 130000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
From TASK-105 (knowledge/research/tool-hands-on-checks.md, TeensyPilot runs of 2026-12-16). 1) After each groma scan a detached groma scanner refresh moves a scanner to its newest compatible release (csharp 0.2.3 to 0.2.4), so exact pins do not hold. automaticUpdates: false in config.json stops it, but only the interactive Plugins screen sets it; ask for a command (or a groma plugin add --exact / init flag). The factory writes the key meanwhile (decision-15, conventions §5.2), and that write retires when the command exists. 2) @groma/scanner-cpp 0.1.1 produces nothing when one file fails to parse (an X-macro), and groma scan exits 0; ask for per-file skipping and a non-zero exit or a --strict flag. Publishing outside the repo, so the owner sends it.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A draft issue asks for a non-interactive way to turn off automatic scanner updates, and shows a pinned scanner moving after a scan
- [x] #2 A second draft asks for per-file skipping and a non-zero exit or --strict, with a minimal X-macro file that reproduces it
- [ ] #3 The owner has sent both, and the task links them
- [x] #4 A follow-up task covers removing the factory's automaticUpdates write once groma has the command
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-19: the drafts are ready to send, reproduced with groma 0.8.0 where they show output. TASK-164 covers removing the write.
<!-- SECTION:NOTES:END -->
