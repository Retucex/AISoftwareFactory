---
id: TASK-68
title: Document parallel work in worktrees and branches in workflow.md
status: Done
assignee: []
created_date: '2026-12-15T03:00:07Z'
updated_date: '2026-12-15T21:29:31Z'
labels:
  - docs
dependencies: []
references:
  - knowledge/research/parallel-sessions-worktrees.md
priority: low
ordinal: 76000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Per decision-12. A short section: what collides (ports, dependency installs, backlog browser on 6420, board edits on branches conflicting at merge), BACKLOG_CWD as an opt-in single board, claude -w as one Claude Code way to make a worktree (ignore .claude/worktrees/). Describe options; prescribe none.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 workflow.md has the section, stack-specific parts named as such
- [x] #2 Nothing in it reads as required
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
workflow.md §10 Parallel work: collisions (ports, installs, backlog browser 6420/--port, board edits on branches at full only), options (BACKLOG_CWD opt-in, plain git worktree, Claude Code claude -w marked adapter-specific). Every option worded as optional. user-guide §6 points to it. Checked: backlog browser has -p/--port; factory index --check ok.
<!-- SECTION:NOTES:END -->
