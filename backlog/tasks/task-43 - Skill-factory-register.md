---
id: TASK-43
title: 'Skill: /factory-register'
status: Done
assignee: []
created_date: '2026-12-14T00:33:17Z'
updated_date: '2026-12-18T04:25:06Z'
labels:
  - build
dependencies:
  - TASK-135
ordinal: 51000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
A factory-<verb> skill (distribution.md §6) that asks about the repo's team, where it belongs (personal, team or org workspace) and its footprint, then runs factory register (TASK-20). Settle the specs/full guess in docs/user-guide.md §3 when a team first adopts at specs.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Skill asks team, workspace and footprint, then runs factory register
- [x] #2 docs/user-guide.md updated (TASK-32)
<!-- AC:END -->

## Comments

<!-- COMMENTS:BEGIN -->
author: Claude
created: 2026-12-14T03:30:23Z

---

From TASK-26 (knowledge/research/writing-for-agents.md, decision-10 proposed): write this skill to writing-for-agents' SKILL-MECHANICS. A person starts it (workflow.md §9), so make it user-invoked (disable-model-invocation: true, a one-line human-facing description): no context load. /factory is the router skill that names it. Carry the index-first reading rule (workspace CLAUDE.md rule 10) into any step that reads the workspace's docs.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
skills/factory-register looks at the repo, asks team, workspace and footprint, runs factory register and completes the repo doc. Smoke run at footprint none passed and left the repo clean. The specs/full guess in the user guide stays until a team first adopts at specs.
<!-- SECTION:FINAL_SUMMARY:END -->
