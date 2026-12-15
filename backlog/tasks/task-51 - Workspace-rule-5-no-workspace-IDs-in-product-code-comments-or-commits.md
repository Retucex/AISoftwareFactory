---
id: TASK-51
title: 'Workspace rule 5: no workspace IDs in product code, comments or commits'
status: Done
assignee: []
created_date: '2026-12-14T19:35:02Z'
updated_date: '2026-12-15T21:32:08Z'
labels:
  - docs
dependencies: []
priority: low
ordinal: 59000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Rule 5 of the workspace CLAUDE.md template forbids factory mentions in PR descriptions only. Finishing TASK-6.7, the agent wrote a workspace task ID (PF-10) into a product code comment and caught it only on a self-check. Widen the rule to code, comments and commit messages, and say what to write instead (the behaviour, not the ID). Finding 9 in knowledge/research/brownfield-slice-teensypilot.md.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Template rule 5 covers code, comments, commit messages and PRs
- [x] #2 The tracker doc's implement guidance repeats it where tasks are read
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Template rule 5 now states the positive target (product output reads as the team's own work; code, comments, commits and PRs describe the behaviour) and keeps workspace IDs, the factory and workspace links in the workspace. issue-tracker-backlog.md repeats it under Read a task, scoped to when <workspace> is not the product repo (at full the board is the team's own). Bench: fast-lane-fix and vertical-slice gained an info check (no BENCH- in src, tests or commit messages); --solution passes it and a leaked comment or commit fails it. Agent smoke run could not start on this machine: Claude Code's sandbox needs socat.
<!-- SECTION:NOTES:END -->
