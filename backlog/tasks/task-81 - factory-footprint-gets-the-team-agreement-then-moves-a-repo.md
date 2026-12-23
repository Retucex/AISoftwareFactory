---
id: TASK-81
title: factory-footprint gets the team agreement, then moves a repo
status: Done
assignee: []
created_date: '2026-12-15T22:51:02Z'
updated_date: '2026-12-23T20:55:46Z'
labels:
  - ready-for-agent
  - build
  - move-footprint
dependencies:
  - TASK-206
documentation:
  - knowledge/research/onboarding-slice-teensypilot.md
  - knowledge/ideas/move-footprint.md
  - >-
    openspec/changes/archive/2026-12-23-move-footprint/specs/factory-skills/spec.md
  - openspec/changes/archive/2026-12-23-move-footprint/proposal.md
modified_files:
  - skills/factory-footprint/SKILL.md
  - skills/factory-footprint/agents/openai.yaml
  - skills/factory/SKILL.md
  - README.md
  - docs/workflow.md
  - docs/user-guide.md
priority: medium
ordinal: 89000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change move-footprint. factory footprint does the exact steps, but it cannot know whether the team agreed. In both directions a move changes files others may rely on, so the skill asks who works in the repo and needs a clear yes before it runs the command, then says what to review and how to finish. First asked for as a skill that did the move itself; the grilling split it into a command and this skill.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Following the skill in a scratch workspace covers each scenario of the delta spec factory-skills, and the task notes hold the results
- [x] #2 claude plugin validate skills passes, and the skill is user-only
- [x] #3 docs/workflow.md §8 and §9, docs/user-guide.md and README.md no longer call it planned
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
The skill `/factory-footprint` (user-only: `disable-model-invocation`, and `allow_implicit_invocation: false` in agents/openai.yaml) settles who agrees, runs `factory footprint` and relays its output. `/factory` names it too.

Followed by hand on 2026-12-23, by the agent that wrote it (it also played the person; no fresh agent session was run), in a scratch workspace with the pinned real tools, own HOME and FACTORY_HOME and no network, on two repos at `none`:

- **Team not asked** (`api full`): the history shows Ana beside Kim, and the person says that they were not asked. No command was run; the answer is that Ana's agreement is missing, with a message to send. The repo's branches and commit, and its footprint, were unchanged at the end.
- **Solo repo** (`solo full`): the history shows Kim only, and Kim agrees. The command ran and the answer names branch `factory-footprint-full`, the four steps, the renumbered items, and the warnings (label `hardware` not on the new board, a mention in main.c, WS-3 staying as api has it too).
- **Around them:** edited skills' config, uncommitted changes and a task in progress were refused with nothing changed; finishing before the merge was refused; giving up dropped the record; after the merge a changed glossary stopped the finish run until it was on main and the person agreed to `--yes`; then the repo went back from `full` to `none`.

Changed from what this showed: the skill says where the missing label goes, since the command's warning does not, and no longer asks for a list of the edits to the skills' config, which the command shows only in a terminal. After the walk the bullets saying what a move means for the team were corrected for moves between `specs` and `full`, where only the board moves.
<!-- SECTION:NOTES:END -->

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
