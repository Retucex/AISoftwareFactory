---
id: TASK-91
title: Investigate cloning referenced stores with the machine's git credentials
status: Done
assignee: []
created_date: '2026-12-16T18:47:38Z'
updated_date: '2026-12-19T20:51:04Z'
labels:
  - decision
dependencies: []
references:
  - knowledge/research/cloning-referenced-stores.md
priority: low
ordinal: 109000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Doctor clones a referenced store with whatever git credentials the machine has (decision-14). For employer code (design-review-2026-12-10, round 3: it stays on the employer's infrastructure or local only), a clone made without a person's say-so may be unacceptable. Investigate whether doctor should never clone under --yes, ask every time, or only print the git clone command, and how requirements gathering records the team's rule. Owner decides.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A research note states when doctor clones today, with and without --yes
- [x] #2 The note compares never cloning under --yes, always asking, and only printing the command, including for employer code
- [x] #3 The note says where requirements gathering records the team's rule
- [x] #4 The owner's choice is an accepted decision, and any behaviour change has a task or change
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-19: the research is done, with a recommendation: knowledge/research/cloning-referenced-stores.md. Next step: the owner decides, then record the decision and put the follow-up work on the board.

The owner accepted the recommendation on 2026-12-19: decision-20, built by TASK-165.
<!-- SECTION:NOTES:END -->
