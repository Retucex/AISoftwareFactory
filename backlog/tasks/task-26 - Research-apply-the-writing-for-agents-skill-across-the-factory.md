---
id: TASK-26
title: 'Research: apply the writing-for-agents skill across the factory'
status: Done
assignee: []
created_date: '2026-12-12T02:01:58Z'
updated_date: '2026-12-14T03:30:40Z'
labels:
  - research
dependencies: []
documentation:
  - knowledge/research/matt-pocock-skills.md
priority: medium
ordinal: 34000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Investigate mattpocock-skills:writing-for-agents (adopted for writing factory skills in knowledge/research/matt-pocock-skills.md) and apply it to the factory's agent-facing text.

Questions: what the skill actually prescribes (read it, don't summarise from memory); which factory files it applies to (CLAUDE.md, docs/workflow.md, docs/conventions.md, templates/, prompts, subagent definitions, skills and the adapter's install output); where they break its guidance today; and whether it should become the house rule for writing agent-facing docs (and if so, where that rule lives so new files follow it).

Keep it stack agnostic: the skill comes from one upstream, so record what is general advice versus Claude-specific. Weigh fixes against token cost (rule 5) and the benchmark work in TASK-25 so a rewrite can be shown to help, not just to differ.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Research doc summarises what writing-for-agents prescribes, citing the skill itself
- [x] #2 Every agent-facing file in the factory is listed with the gaps found against the skill
- [x] #3 Decision recorded on whether the skill becomes the house rule for agent-facing writing, and where that rule lives
- [x] #4 Follow-up tasks to rewrite the files are on the board, or the doc says why none are needed
- [x] #5 Frontmatter-and-index-first reading is checked against the skill and carried into whatever agent-facing files the factory installs into a workspace (factory init/register, skills, subagents), not only this repo's CLAUDE.md and conventions
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Research in knowledge/research/writing-for-agents.md: what the skill prescribes (cited from the pinned v1.3.1), every agent-facing file with its gaps (a few lines, no rewrite needed), decision-10 (proposed: the skill becomes the house rule, living in conventions.md). Index-first reading added to the workspace CLAUDE.md template as rule 10 (a48c6cc); a one-trial smoke showed no change yet. Follow-ups: TASK-46 (measure the rule), TASK-47 (template pointers and the duplicated domain-modeling line), TASK-48 (conventions section if decision-10 is accepted); TASK-43 commented with the skill-mechanics advice.
<!-- SECTION:FINAL_SUMMARY:END -->
