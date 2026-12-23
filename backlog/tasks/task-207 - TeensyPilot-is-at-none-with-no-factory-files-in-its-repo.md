---
id: TASK-207
title: TeensyPilot is at none, with no factory files in its repo
status: To Do
assignee: []
created_date: '2026-12-23T04:56:34Z'
labels:
  - ready-for-human
  - move-footprint
dependencies:
  - TASK-204
documentation:
  - openspec/changes/move-footprint/specs/footprint-move/spec.md
  - openspec/changes/move-footprint/proposal.md
  - knowledge/research/onboarding-slice-teensypilot.md
priority: medium
ordinal: 225000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change move-footprint, and the command's first real use. The owner wants product repos free of factory files, and TeensyPilot holds its board, specs, glossary, map and docs/agents/. It has 13 finished tasks, one decision and no open task (2026-12-22). The owner reviews and merges the pull request. personal-factory is on toolkit 0.3.0 and is refreshed first.

> [!question] Guess
> personal-factory runs an installed release, so this probably waits for one that has the command.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 personal-factory is on a toolkit version that has the command, and factory refresh --check passes there
- [ ] #2 After the merge, the default branch of TeensyPilot has no backlog/, openspec/, groma/, GLOSSARY.md or docs/agents/, and its code is unchanged
- [ ] #3 In personal-factory, factory doctor and factory index --check pass, and the repo doc says footprint: none and names the commit that holds the old board
- [ ] #4 What the move got wrong is on this board as tasks, or the task notes say nothing did
<!-- AC:END -->
