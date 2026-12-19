---
id: TASK-89
title: Design the machine-wide factory layout
status: Done
assignee: []
created_date: '2026-12-16T18:47:37Z'
updated_date: '2026-12-19T20:51:03Z'
labels:
  - decision
dependencies: []
references:
  - knowledge/research/machine-wide-layout.md
priority: medium
ordinal: 107000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Decision-14 places referenced store clones in a machine-wide folder, ${FACTORY_HOME:-${XDG_DATA_HOME:-~/.local/share}/factory}/stores/<id>. That folder is one part of a larger question the owner raised (TASK-10): what factory keeps per machine and how it is reached. Cover where pinned tools live (today one release folder per toolkit version), how factory is put on PATH for a shell and for an agent, where shared store clones live, and what factory view shows when a machine has several workspaces, repos and boards. Owner decides; record the result with backlog decision.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A research note compares options for where pinned tools live, how factory gets on PATH for shells and agents, where shared store clones live, and what factory view shows with several workspaces
- [x] #2 The note says what each option means for existing installs and for decision-14
- [x] #3 The owner's choice is an accepted decision that cites the note
- [x] #4 Follow-up work is on the board
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-19: the research is done, with a recommendation: knowledge/research/machine-wide-layout.md. Next step: the owner decides, then record the decision and put the follow-up work on the board.

The owner accepted the recommendation on 2026-12-19: decision-18. Follow-ups: TASK-166 (launcher), TASK-167 (removing old releases), TASK-168 (workspace switcher).
<!-- SECTION:NOTES:END -->
