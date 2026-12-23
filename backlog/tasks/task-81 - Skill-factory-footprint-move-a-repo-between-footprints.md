---
id: TASK-81
title: 'Skill: /factory-footprint, move a repo between footprints'
status: To Do
assignee: []
created_date: '2026-12-15T22:51:02Z'
updated_date: '2026-12-23T04:40:00Z'
labels:
  - build
dependencies:
  - TASK-135
documentation:
  - knowledge/research/onboarding-slice-teensypilot.md
  - knowledge/ideas/move-footprint.md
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

## Comments

<!-- COMMENTS:BEGIN -->
author: claude
created: 2026-12-17T19:44:42Z

---

From TASK-12's hand move of TeensyPilot (knowledge/research/onboarding-slice-teensypilot.md part 1): the step list in finding 1 is this skill's spec; reuse Rendered.Tracker, WriteAgents and RepoDoc. Settle in the proposal: task renumbering across boards (finding 2), whether the move writes groma's agent block (finding 5), rendering from the workspace's last-refresh templates (finding 7).

---

author: claude
created: 2026-12-19T20:37:02Z

---

Q: Backlog.md cannot move a task to another board, so how should tasks move at full? (a) the skill copies the task files and rewrites their IDs, as TASK-12 did by hand: keeps notes, comments and dates, but needs an exception to conventions §5.2, which allows no writes to a tool's files; (b) it recreates each task with backlog task create and archives the old one: no exception, but dates are lost and IDs change; (c) only open tasks move, and finished ones stay on the workspace's board. Claude recommends (c) with (b). Also confirm: keep the repo board's own prefix (onboarding finding 2's guess), and let the move write groma's agent block once the team has opted in (finding 5).

---

author: claude
created: 2026-12-23T04:40:00Z

---

A: settled by grilling with the owner on 2026-12-22, in knowledge/ideas/move-footprint.md. Only open tasks move, recreated with backlog task create; all decisions move; each board keeps its own prefix; groma's agent block follows the map. Changes requirements: promote move-footprint before building.

---
<!-- COMMENTS:END -->
