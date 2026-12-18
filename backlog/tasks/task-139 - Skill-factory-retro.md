---
id: TASK-139
title: 'Skill: /factory-retro'
status: To Do
assignee: []
created_date: '2026-12-17T23:42:24Z'
updated_date: '2026-12-18T03:10:30Z'
labels:
  - build
  - retrospectives
dependencies:
  - TASK-136
  - TASK-137
  - TASK-135
documentation:
  - openspec/changes/retrospectives/specs/retrospectives/spec.md
priority: medium
ordinal: 157000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change retrospectives. The first factory skill written from scratch under decision-17: CLI first, freeform allowed, ends in the checks.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 model-invocable, loaded by a plain request for a look back; never started or suggested otherwise
- [ ] #2 reviews the session it runs in, transcript first, commits and board changes as the record
- [ ] #3 keeps a finding only if it would recur or the owner was not told, and only if the workspace can act on it; toolkit findings outside the toolkit's workspace are left out, at most named in chat
- [ ] #4 creates each follow-up only after the owner's yes (backlog task create with --ref to the retrospective, backlog decision create, or no action) and ends in factory index
- [ ] #5 workflow.md §8 and §9 and docs/user-guide.md list it; a smoke run on a fixture session
- [ ] #6 asks whether the session saved agent memory that other sessions need, and moves each such memory into the workspace's files after the owner's yes
<!-- AC:END -->
