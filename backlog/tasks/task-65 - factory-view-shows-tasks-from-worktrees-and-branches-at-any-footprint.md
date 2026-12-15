---
id: TASK-65
title: factory view shows tasks from worktrees and branches at any footprint
status: Done
assignee: []
created_date: '2026-12-15T03:00:05Z'
updated_date: '2026-12-15T21:21:00Z'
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
- [x] #1 A task's state in another worktree or branch shows as a badge next to its state on main
- [x] #2 A task that exists only on a branch or in a worktree is listed and marked
- [x] #3 Works at footprint full and at none/specs (board in the workspace repo)
- [x] #4 factory next is unchanged and still reads only the local board
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-15: Work/Elsewhere.cs reads the board repo with git: other worktrees (files on disk, uncommitted and untracked included) and local or fetched branches not merged into HEAD. Only task files a place changed since its merge base are read, so stale branches show nothing. A differing status is a badge after the status column; a task only elsewhere is listed with an 'only' badge, no updates, and its file text as content. Branch/worktree names holding a task ID (board repo and targets/<repo>) badge that task. WorkLoader reads this only for the view (elsewhere: true); factory next and links are unchanged. The view also watches other worktrees' backlog/ and the refs folder. Tests: ElsewhereTests (join, ID matching, view rows) and ElsewhereGitTests (real repo, workspace at the root and in a subfolder). Not checked by eye in a live terminal.
<!-- SECTION:NOTES:END -->
