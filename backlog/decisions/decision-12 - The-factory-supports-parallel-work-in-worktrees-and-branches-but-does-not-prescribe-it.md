---
updated_date: '2026-12-16T19:42:17Z'
id: decision-12
title: >-
  The factory supports parallel work in worktrees and branches but does not
  prescribe it
date: '2026-12-15T02:59:57Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
TASK-31 researched git worktrees for running agent sessions in parallel on one repo (knowledge/research/parallel-sessions-worktrees.md). Worktrees isolate files cheaply, but Backlog.md's task list and view read only the local checkout, and status edits made on task branches conflict at merge. A first recommendation (worktree per task, board edits routed to the main checkout, factory next claiming tasks by worktree) was judged to impose a way of working.

### Related

- TASK-31: the research and the work it led to
- knowledge/research/parallel-sessions-worktrees.md
- no change: a stance on parallel work; factory view's reading of other worktrees was built before this repo used OpenSpec changes
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
The factory works correctly when someone uses worktrees, branches or clones, and requires none of them. factory view shows tasks from the main checkout, worktrees and local or fetched branches at every footprint, with other locations' states as badges. factory next keeps reading only the local board. Parallel work is documented in workflow.md: what collides, BACKLOG_CWD as an opt-in single board, and claude -w as one Claude Code way to make a worktree. No worktree-per-task rule, naming convention or default edit routing.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
Teams keep their own way of splitting work; nothing new is asked of anyone. Board edits on branches can still conflict at merge for those who do not opt in to BACKLOG_CWD; the view makes them visible before the merge. The view's cross-branch part parses Backlog.md task files directly, so an upstream format change hits it first. continue stays cheap and unchanged.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
Adopt with limits: worktree per task named after it, factory env setting BACKLOG_CWD by default, factory next treating a live worktree as a claim (dropped: imposes a workflow). Not supporting worktrees at all (the view would mislead anyone who uses them).
<!-- SECTION:ALTERNATIVES:END -->

