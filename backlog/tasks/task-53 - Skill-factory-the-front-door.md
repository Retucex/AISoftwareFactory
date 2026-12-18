---
id: TASK-53
title: 'Skill: /factory, the front door'
status: Done
assignee: []
created_date: '2026-12-14T19:46:39Z'
updated_date: '2026-12-18T05:13:39Z'
labels:
  - build
  - factory-front-door
dependencies:
  - TASK-135
documentation:
  - >-
    openspec/changes/archive/2026-12-18-factory-front-door/specs/factory-skills/spec.md
ordinal: 61000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
The factory router skill (workflow.md §8 and §9, distribution.md §6): says where the person is (workspace, registered repo, in-progress task, open OpenSpec change) and names the next command to type. It can build on factory next. Write it to writing-for-agents' SKILL-MECHANICS (decision-10): user-invoked, one-line human-facing description.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Skill reports where you are and names the next command
- [x] #2 docs/user-guide.md updated (TASK-32)
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
skills/factory is the front door: reads factory next, openspec list and the Ideas table, and names the next command. Change factory-front-door allows its name in the factory-skills spec. Smoke run in this workspace named the tasks in progress and 'continue'; the unregistered-repo scenario was not run.
<!-- SECTION:FINAL_SUMMARY:END -->
