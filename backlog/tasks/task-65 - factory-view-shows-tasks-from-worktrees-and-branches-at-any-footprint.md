---
id: TASK-65
title: factory view shows tasks from worktrees and branches at any footprint
status: To Do
assignee: []
created_date: '2026-12-15T03:00:05Z'
labels:
  - build
dependencies: []
references:
  - knowledge/research/parallel-sessions-worktrees.md
priority: medium
ordinal: 73000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Per decision-12. Besides the main checkout, the view reads the board from each worktree (uncommitted edits included) and each local or already-fetched branch, wherever the board lives (product repo at full, workspace repo at none and specs). It never fetches by itself. Branches and worktrees whose name holds a task ID are shown against that task; nothing depends on that naming.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 A task's state in another worktree or branch shows as a badge next to its state on main
- [ ] #2 A task that exists only on a branch or in a worktree is listed and marked
- [ ] #3 Works at footprint full and at none/specs (board in the workspace repo)
- [ ] #4 factory next is unchanged and still reads only the local board
<!-- AC:END -->
