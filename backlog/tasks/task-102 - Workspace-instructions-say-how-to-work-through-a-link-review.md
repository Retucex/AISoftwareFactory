---
id: TASK-102
title: Workspace instructions say how to work through a link review
status: Done
assignee: []
created_date: '2026-12-16T18:57:39Z'
updated_date: '2026-12-19T20:27:07Z'
labels:
  - build
  - docs
  - link-review
dependencies:
  - TASK-98
documentation:
  - openspec/changes/archive/2026-12-17-link-review/specs/init/spec.md
priority: medium
ordinal: 120000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice 5 of change link-review. templates/workspace/CLAUDE.md and the toolkit CLAUDE.md: when asked to review links, run factory index --review --json and, per candidate, read the items, then add the link, record 'no change:', settle the guess, or leave it and say why. Agent-facing text: conventions §7. Spec: init 'Link review in the workspace instructions'.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Both CLAUDE.md files carry it, written to conventions §7
- [x] #2 Template tests updated where they quote it
<!-- AC:END -->
