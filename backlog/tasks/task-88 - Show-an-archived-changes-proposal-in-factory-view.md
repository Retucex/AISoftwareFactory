---
id: TASK-88
title: Show an archived change's proposal in factory view
status: Done
assignee: []
created_date: '2026-12-16T16:52:48Z'
updated_date: '2026-12-16T16:57:41Z'
labels:
  - build
  - cli
dependencies: []
documentation:
  - openspec/specs/view/spec.md
  - docs/conventions.md
priority: medium
ordinal: 102000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
factory view shows no text for an archived change: it reads change text with openspec show, and openspec show (2.3.0, checked 2026-12-16) does not find archived changes, by name or by dated folder. The proposal is the record of why a spec changed, so it is what a reader wants once the change is archived.

Add a read-only exception row to conventions §5.2: factory view reads an archived change's proposal.md and its delta specs under openspec/changes/archive/<date>-<name>/, because openspec show does not find archived changes. It is low risk: the files are author-written markdown, not a tool-internal format, and an archived change is frozen. The row is retired when OpenSpec gains a command that shows an archived change.

This changes a requirement of the view spec (what the text pane shows for an archived change), so it goes through an OpenSpec change first (CLAUDE.md rule 9).

Open for promotion: whether factory links --json gains the proposal's path for an archived change, so agents can read it too.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 An OpenSpec change for the view spec is promoted, sliced and archived
- [x] #2 conventions §5.2 has the new row, naming the reader, the files and why
- [x] #3 Selecting an archived change in factory view shows its proposal.md, then its delta specs, rendered as markdown; nothing is written
- [x] #4 An archived change with no proposal.md shows a short note instead of failing
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Through the archived-change-text change (promoted, two slices, archived): conventions §5.2 has the read-only row; factory view shows an archived change's proposal, design and delta specs; factory links gives its proposal.md path as open, settling the open question in favour of agents (schemaVersion unchanged).
<!-- SECTION:FINAL_SUMMARY:END -->
