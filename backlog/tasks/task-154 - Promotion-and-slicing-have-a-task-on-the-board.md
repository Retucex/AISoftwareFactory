---
id: TASK-154
title: Promotion and slicing have a task on the board
status: Done
assignee: []
created_date: '2026-12-18T05:01:56Z'
updated_date: '2026-12-19T20:37:02Z'
labels:
  - decision
dependencies: []
references:
  - knowledge/retros/2026-12-17-notices-session.md
modified_files:
  - docs/workflow.md
  - skills/factory-promote/SKILL.md
  - skills/factory-slice/SKILL.md
ordinal: 172000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
The rule is that a phase's tasks go on the board before its work (workflow §1), but nothing in the flow says so for promotion and slicing: in the notices session both ran with no task, and /factory-promote and /factory-slice do not mention one. Either the skills create or claim one, or workflow §1 says the change itself is the record. Finding F12 of knowledge/retros/2026-12-17-notices-session.md.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 workflow.md §1 says whether promoting an idea and slicing a change need a task, and why
- [x] #2 /factory-promote and /factory-slice do what it says
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Settled: promoting and slicing need no task of their own; the idea doc, the change's folder and factory next are the record (workflow §1). A task that asked for a change becomes one of its slices. Chosen by the agent while the owner was away: easy to reverse, so no decision record.
<!-- SECTION:NOTES:END -->
