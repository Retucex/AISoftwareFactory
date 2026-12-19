---
id: TASK-88.4
title: factory view shows an archived change's text
status: Done
assignee: []
created_date: '2026-12-16T16:55:51Z'
updated_date: '2026-12-19T20:27:03Z'
labels:
  - build
  - cli
  - archived-change-text
dependencies:
  - TASK-88.3
documentation:
  - openspec/changes/archive/2026-12-16-archived-change-text/proposal.md
parent_task_id: TASK-88
priority: medium
ordinal: 106000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Spec: view, 'Archived change text'. Add the conventions §5.2 row first, then ItemContent reads proposal.md, design.md and specs/*/spec.md from the archive folder.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 conventions §5.2 has the row: reader, files, why, when it retires
- [x] #2 The text pane shows proposal, design, then each delta under its spec's name; an empty folder gives a note
- [x] #3 Unit tests on a fixture archive folder
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-16: the owner checked factory view in a live terminal; archived changes show their text as expected.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
conventions §5.2 row added. ItemContent.ArchivedChangeMarkdown shows proposal, design, then each delta under 'Delta: <spec>' (tasks.md left out: it is generated); an empty folder gives a note. Tested on a fixture folder, also through Load. Not checked in a live terminal: the TUI needs one.
<!-- SECTION:FINAL_SUMMARY:END -->
