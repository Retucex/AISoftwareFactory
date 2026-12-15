---
id: TASK-81
title: 'Skill: /factory-footprint, move a repo between footprints'
status: To Do
assignee: []
created_date: '2026-12-15T22:51:02Z'
labels:
  - build
dependencies: []
priority: medium
ordinal: 89000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
workflow.md §9 documents /factory-footprint (team opts in further: folders moved, one key changed) but no task covered it. Move a registered repo's specs, glossary, tasks and map between footprint none, specs and full, through the owning tools, and update knowledge/repos/<repo>.md. TASK-12 is the first real use. See knowledge/research/holistic-gap-review.md §5.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 The skill moves a repo none to specs to full and back, with factory doctor and factory index --check passing after each move
- [ ] #2 Nothing is written to the product repo before its team opts in; files that move into it go through a PR
<!-- AC:END -->
