---
id: TASK-160
title: The role of decisions in the workflow is reviewed and settled
status: Done
assignee: []
created_date: '2026-12-19T18:10:05Z'
updated_date: '2026-12-21T18:32:58Z'
labels:
  - ready-for-human
dependencies: []
references:
  - docs/workflow.md
  - docs/conventions.md
documentation:
  - knowledge/research/role-of-decisions.md
ordinal: 178000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
The owner asked for this review on 2026-12-19. Decisions touch most steps of the workflow: grilling and factory-glossary record them, a proposal opens with a `Decisions:` line, each decision has a Related list that must name its change, decision tasks under a map lead to them, and `factory index` checks the links. Twelve of the 17 decisions here name no change and carry a `no change:` bullet instead. The rules are in docs/workflow.md §2, §3 and §6 and docs/conventions.md §5.1.

Scope, confirmed by the owner on 2026-12-21: whether decisions earn this upkeep, and what a decision is for next to specs, proposals, conventions and CLAUDE.md rules.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A doc in knowledge/ says, for each workflow step that writes, reads or checks decisions, what the decision is used for there and whether to keep, change or drop that use
- [x] #2 It says when something is recorded as a decision rather than a spec requirement, a proposal bullet, a convention or a CLAUDE.md rule
- [x] #3 The owner has agreed the outcome, and each agreed change is a task on the board or an idea doc
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-19: the review is in knowledge/research/role-of-decisions.md. It recommends keeping decisions and cutting three pieces of upkeep. Waiting for the owner's agreement; then its Recommendation becomes one change and one docs task.

2026-12-21: the owner confirmed the scope and asked for recommendations. After a recount the review now recommends two changes, not three: drop the possibly-related check, and say in workflow §6 where a choice is recorded. The Decisions: line stays. Waiting for the owner to agree.

2026-12-21: the owner agreed. Dropping the possibly-related check is TASK-172 (change drop-related-pairs); the workflow §6 text is TASK-173.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
The review (knowledge/research/role-of-decisions.md) keeps decisions and the required Decisions: line. Two agreed changes are on the board: TASK-172 and TASK-173.
<!-- SECTION:FINAL_SUMMARY:END -->
