---
id: TASK-42
title: >-
  factory next: list resume candidates, in progress first, then ready by
  priority
status: In Progress
assignee: []
created_date: '2026-12-12T19:19:10Z'
updated_date: '2026-12-12T19:19:16Z'
labels:
  - build
  - cli
dependencies: []
priority: medium
ordinal: 50000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
One call that tells a fresh session what to work on: In Progress tasks first, each with its latest implementation note (where the next step lives), then To Do tasks whose dependencies are all Done, sorted by priority then ordinal. Reads backlog/tasks/*.md directly in the C# CLI (no Node start-up). The workspace CLAUDE.md template points 'continue' at it. Found by the TASK-30 bench: Haiku skipped the board and took the distractor in 2 of 3 runs.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 factory next prints In Progress tasks with their latest note, then ready To Do tasks sorted by priority
- [ ] #2 Workspace CLAUDE.md template and this repo's CLAUDE.md say to run it when resuming
- [ ] #3 The continue bench, Haiku, 3 trials, compared before and after
<!-- AC:END -->
