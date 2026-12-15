---
id: TASK-79
title: Decide what the factory does in test, release and operate
status: To Do
assignee: []
created_date: '2026-12-15T22:51:01Z'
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
- [ ] #1 A decision (backlog decision) states the factory's scope in test, release and operate
- [ ] #2 workflow.md §1-2 and the README lifecycle match the decision, and follow-up tasks exist for what it says to build
<!-- AC:END -->
