---
id: TASK-126
title: 'Skill: /factory-slice, forked from to-tickets'
status: To Do
assignee: []
created_date: '2026-12-17T22:24:52Z'
updated_date: '2026-12-18T00:16:02Z'
labels:
  - build
dependencies:
  - TASK-135
references:
  - knowledge/research/notices-session-retrospective.md
documentation:
  - docs/workflow.md
priority: medium
ordinal: 144000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
workflow.md §2 step 4 by hand today: the house style for slice tasks lives only in earlier tasks (TASK-118, TASK-120). Retrospective: knowledge/research/notices-session-retrospective.md.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 writes one task per vertical slice: labels (build or docs plus the change name), a 'Slice of change <name>' description, --doc the delta spec, groma: references looked up in the map, native dependencies
- [ ] #2 reads each task's text against the requirements of the spec it names and fixes contradictions before publishing
- [ ] #3 runs factory tasks-md <change> after publishing
- [ ] #4 workflow.md §8 and §9 list it; docs/user-guide.md updated
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
decision-17: start as a fork of upstream to-tickets with a provenance note; uses the CLI for task creation and ends in factory tasks-md.
<!-- SECTION:NOTES:END -->
