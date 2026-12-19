---
id: TASK-97
title: Workspace instructions carry the Decisions line and the Related link
status: Done
assignee: []
created_date: '2026-12-16T18:57:22Z'
updated_date: '2026-12-19T20:27:04Z'
labels:
  - build
  - docs
  - decision-change-links
dependencies:
  - TASK-95
documentation:
  - openspec/changes/archive/2026-12-16-decision-change-links/specs/init/spec.md
priority: medium
ordinal: 115000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice 3 of change decision-change-links. templates/workspace/CLAUDE.md and the toolkit CLAUDE.md tell the agent to open a proposal's What Changes with a Decisions: line (or none) and to add change:<name> to the Related list of each decision a change builds. Agent-facing text: follows conventions §7. Spec: init requirement 'Decision and change links in the workspace instructions'.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Both CLAUDE.md files carry the rule, written to conventions §7
- [x] #2 The init and refresh tests that pin the template still pass, updated where they quote it
<!-- AC:END -->
