---
id: TASK-24
title: 'Research: does the factory need session handoffs at all?'
status: Done
assignee:
  - '@claude'
created_date: '2026-12-12T01:35:26Z'
updated_date: '2026-12-12T01:40:37Z'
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
- [x] #1 A fresh session is started from the board and docs alone, ignoring TASK-6's Handoff note, and what it lacks is recorded
- [x] #2 Each gap is fixed where it belongs (board, docs, workspace CLAUDE.md), or a handoff is shown to carry something with no other home
- [x] #3 Outcome recorded: no handoff, or a scoped one with a cleanup rule
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Outcome: no handoff. Every item in TASK-6's Handoff note had a home; gaps fixed there (dependencies on TASK-5, 17, 6.7; session-start command in 6.7 notes; scope rule and 'no handoff notes' in workflow.md §1; Tools section in CLAUDE.md; pio path in the workspace repo doc). Write-up: knowledge/research/session-handoffs.md.
<!-- SECTION:NOTES:END -->
