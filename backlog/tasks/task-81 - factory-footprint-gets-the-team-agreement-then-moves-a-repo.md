---
id: TASK-81
title: factory-footprint gets the team agreement, then moves a repo
status: In Progress
assignee: []
created_date: '2026-12-15T22:51:02Z'
updated_date: '2026-12-23T05:58:43Z'
labels:
  - ready-for-agent
  - build
  - move-footprint
dependencies:
  - TASK-206
documentation:
  - knowledge/research/onboarding-slice-teensypilot.md
  - knowledge/ideas/move-footprint.md
  - openspec/changes/move-footprint/specs/factory-skills/spec.md
  - openspec/changes/move-footprint/proposal.md
priority: medium
ordinal: 89000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change move-footprint. factory footprint does the exact steps, but it cannot know whether the team agreed. In both directions a move changes files others may rely on, so the skill asks who works in the repo and needs a clear yes before it runs the command, then says what to review and how to finish. First asked for as a skill that did the move itself; the grilling split it into a command and this skill.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Following the skill in a scratch workspace covers each scenario of the delta spec factory-skills, and the task notes hold the results
- [ ] #2 claude plugin validate skills passes, and the skill is user-only
- [ ] #3 docs/workflow.md §8 and §9, docs/user-guide.md and README.md no longer call it planned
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
