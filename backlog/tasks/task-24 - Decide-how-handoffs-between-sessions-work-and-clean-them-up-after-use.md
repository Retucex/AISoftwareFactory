---
id: TASK-24
title: Decide how handoffs between sessions work, and clean them up after use
status: To Do
assignee: []
created_date: '2026-12-12T01:35:26Z'
labels:
  - decision
dependencies: []
documentation:
  - docs/workflow.md
priority: medium
ordinal: 32000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Handoffs between sessions are ad hoc today: TASK-6 carried a hand-written 'Handoff' block in its notes, and a stale one stayed until it was overwritten. The pinned mattpocock-skills ships handoff (writes to the OS temp dir, user-invoked only, not linked to any task, lost on reboot, never cleaned up on purpose) and in-progress claude-handoff (seeds a claude --bg agent, Claude Code only).

Proposal (owner has not confirmed): a factory handoff that writes one marked Handoff block into the active Backlog.md task's notes, linking artifacts instead of copying them, with suggested skills. The session that picks it up deletes the block once it has taken over, leaving a one-line 'picked up <date>'; anything durable goes to notes, docs or commits, never only the handoff. Optional SessionStart hook to surface a pending handoff goes in the adapter (TASK-8), keeping the core tool-agnostic.

Decide: where it lives (task notes, a gitignored workspace file, or upstream's temp dir), who cleans it up and when, and whether to wrap or replace the upstream skill.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Decision recorded with backlog decision
- [ ] #2 workflow.md describes writing and picking up a handoff
- [ ] #3 The skill or wrapper is in the toolkit and the TASK-6 handoff is migrated to it
<!-- AC:END -->
