---
id: TASK-31
title: 'Research: git worktrees for parallel sessions on one repo'
status: Done
assignee: []
created_date: '2026-12-12T02:20:09Z'
updated_date: '2026-12-15T03:00:12Z'
labels:
  - research
dependencies: []
references:
  - knowledge/research/session-start-folder.md
priority: medium
ordinal: 39000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Find out whether git worktrees should be how the factory runs several agent sessions in parallel on the same repo, one task per worktree, without them clobbering each other's files.

Questions:
- Isolation: what is shared between worktrees (refs, stash, hooks, config, the object store) and what can still collide (same branch, ports, build outputs, caches, lock files).
- Shared state: the Backlog.md board and OpenSpec live in the repo, so how do task status changes made in one worktree reach the others? Can only one place own board edits? Same for workspace mode, where the board lives in a separate workspace repo.
- Session start: does the SessionStart-hook approach in session-start-folder.md still map a worktree to its workspace (it shares origin)? Do CLAUDE.md, settings and memory load right in a worktree?
- Tooling: what agent tools already offer (Claude Code worktree isolation for subagents and sessions, others), kept stack agnostic, with the Claude Code part named as such.
- Cost: setup time and disk per worktree, dependency installs, prompt-cache effects of parallel sessions.
- Lifecycle: creating, naming, merging back, cleaning up; how it fits the workflow in docs/workflow.md and the branch-per-task habit.
- Alternatives: separate clones, containers, a single session with subagents.

Start from prior knowledge, then check against primary sources and a small hands-on try with two sessions on a test repo.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Findings doc in knowledge/research/ answers each question, with guesses marked
- [x] #2 Hands-on try with two parallel sessions in worktrees on one test repo, results recorded
- [x] #3 Recommendation: adopt, adopt with limits, or not, and how board updates stay consistent
- [x] #4 Follow-up build or decision tasks created if adopted
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-14: findings in knowledge/research/parallel-sessions-worktrees.md. Recommendation: adopt with limits; board edits always go to the main checkout (factory env exports BACKLOG_CWD in a linked worktree; tested working). Key facts: task list/view --json see only the local checkout; status edits on task branches conflict at merge; claude -w bases on origin's default branch. AC #4 waits for the owner to accept.

2026-12-14: owner chose 'support, don't prescribe' over the adopt-with-limits proposal (decision-12). Follow-ups: TASK-65 (view across worktrees and branches), TASK-66 (view auto-reload), TASK-67 (dispatcher fallback in worktrees), TASK-68 (workflow.md section).
<!-- SECTION:NOTES:END -->
