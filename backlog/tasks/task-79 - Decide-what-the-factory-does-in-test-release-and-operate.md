---
id: TASK-79
title: Decide what the factory does in test, release and operate
status: Done
assignee: []
created_date: '2026-12-15T22:51:01Z'
updated_date: '2026-12-20T04:44:26Z'
labels:
  - decision
dependencies: []
priority: medium
ordinal: 87000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Today test is tdd inside implement, release is openspec archive, and operate has nothing (incidents, production bugs, dependency upkeep, retiring a feature). Decide, stack agnostic, what the factory owns at each stage and what it hands to the team's own tooling, even if the answer is 'record it and hand off'. See knowledge/research/holistic-gap-review.md §2.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A decision (backlog decision) states the factory's scope in test, release and operate
- [x] #2 workflow.md §1-2 and the README lifecycle match the decision, and follow-up tasks exist for what it says to build
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-19: a proposed decision is written (decision-21). The owner accepts, changes or rejects it. On acceptance: set it accepted, edit workflow.md §1-2 and the README lifecycle to match, and create the follow-ups its Consequences name.

2026-12-19: the owner wants this open ended: free text, at setup or any point, says what the factory does. decision-21 is rewritten to that, still proposed. Open: the Guess in it (does the text lift the ask-first rule only where it clearly says so?).

2026-12-20: decision-21 is rewritten again with the owner: an operator playbook (text linking skills, scripts, anything) and an opt-in wizard, /factory-playbook, that offers common flows. Still proposed, waiting for the owner's yes. This replaces the open point in the note above: the playbook sets the freedom per action, and anything not mentioned keeps ask-first.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
decision-21 is accepted: an operator playbook says what the factory does in test, release and operate, with a default when there is none. README, workflow.md §1-2 and the glossary match it. Follow-ups: TASK-169 (agents follow the playbook; starts the change) and TASK-170 (the /factory-playbook wizard).
<!-- SECTION:FINAL_SUMMARY:END -->
