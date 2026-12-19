---
id: TASK-90
title: Investigate store id clashes across workspaces
status: Done
assignee: []
created_date: '2026-12-16T18:47:37Z'
updated_date: '2026-12-19T20:51:03Z'
labels:
  - decision
dependencies: []
references:
  - knowledge/research/store-id-clashes.md
priority: low
ordinal: 108000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
OpenSpec's store registry is machine-wide, so two workspaces can give the same id to different repos (decision-14). When doctor finds an id already registered to a clone whose origin is not the git URL in factory.yml, should that be an error or a warning, and should a workspace be able to pick a local alias for a referenced store? Investigate, then the owner decides. Until then doctor warns.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A reproduced clash between two workspaces shows what OpenSpec and doctor do today
- [x] #2 The options are compared: error or warning, and with or without a local alias
- [x] #3 The owner's choice is an accepted decision linked to decision-14
- [x] #4 If it changes doctor's behaviour, a task or change exists for it
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-19: the research is done, with a recommendation: knowledge/research/store-id-clashes.md. Next step: the owner decides, then record the decision and put the follow-up work on the board.

The owner accepted the recommendation on 2026-12-19: decision-19, built by TASK-165.
<!-- SECTION:NOTES:END -->
