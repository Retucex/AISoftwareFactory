---
id: TASK-24
title: 'Research: does the factory need session handoffs at all?'
status: To Do
assignee: []
created_date: '2026-12-12T01:35:26Z'
updated_date: '2026-12-12T01:37:10Z'
labels:
  - research
dependencies: []
documentation:
  - docs/workflow.md
priority: medium
ordinal: 32000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Everything should already be tracked in tasks, docs and commits, so a handoff may only patch gaps. TASK-6's hand-written Handoff note held repo state (git, board), the findings pointer (6.8 doc), the next-step order (could be priority or dependencies), the session-start command (distribution.md section 5 or workspace CLAUDE.md), a scope rule (memory) and tool paths (workspace CLAUDE.md). Each of those has a proper home.

Test: start the next session from the board and docs alone and note what it has to ask or guess. Fix each gap at its home. Only if something remains with no home, design a handoff: where it lives, who deletes it after use (the owner wants it cleaned up automatically), and whether to wrap upstream's handoff skill (writes to the OS temp dir) or claude-handoff (seeds a claude --bg agent).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 A fresh session is started from the board and docs alone, ignoring TASK-6's Handoff note, and what it lacks is recorded
- [ ] #2 Each gap is fixed where it belongs (board, docs, workspace CLAUDE.md), or a handoff is shown to carry something with no other home
- [ ] #3 Outcome recorded: no handoff, or a scoped one with a cleanup rule
<!-- AC:END -->
