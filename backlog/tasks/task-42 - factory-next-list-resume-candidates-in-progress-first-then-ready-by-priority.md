---
id: TASK-42
title: >-
  factory next: list resume candidates, in progress first, then ready by
  priority
status: Done
assignee: []
created_date: '2026-12-12T19:19:10Z'
updated_date: '2026-12-14T00:25:50Z'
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
- [x] #1 factory next prints In Progress tasks with their latest note, then ready To Do tasks sorted by priority
- [x] #2 Workspace CLAUDE.md template and this repo's CLAUDE.md say to run it when resuming
- [x] #3 The continue bench, Haiku, 3 trials, compared before and after
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-12: factory next built (C#, Backlog/Board.cs, Commands/NextCommand.cs), 13 new tests, 107 pass also on AOT. Template rule 3 and this repo's CLAUDE.md and workflow.md §1 point resuming at it; template's eval line now runs only when factory is not on PATH (f95fb3e). Bench (AC 3): Haiku 3/3 on both cace775 and f95fb3e at the same cost: inconclusive. Agents' calls to factory next were denied by the read-only fence (Claude Code dontAsk denies subshells, || and $(...)), and a 3-task fixture is as cheap to read file by file. Plan mode lets the calls through but runs Sonnet instead of Haiku. See docs/benchmarks.md §2.2. AC 3 waits on a fence and fixture that can show the difference.

2026-12-13: this repo's CLAUDE.md now runs tools/factory/factory next (f8a667e): the eval'd installed 0.1.1 has no next and printed help. Product workspaces get next once a release ships it.

2026-12-13: AC 3 rerun with the command actually reaching the agent: before (cace775) Haiku 7/9, twice taking the distractor; after (e448bfd, template asks for a plain factory next) 10/10, every run calling it. The 3-task fixture still cannot show the cost win on a big board (docs/benchmarks.md §2.2).
<!-- SECTION:NOTES:END -->
