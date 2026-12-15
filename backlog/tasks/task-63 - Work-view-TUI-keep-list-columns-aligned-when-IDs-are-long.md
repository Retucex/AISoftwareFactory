---
id: TASK-63
title: 'Work view TUI: keep list columns aligned when IDs are long'
status: Done
assignee: []
created_date: '2026-12-15T02:38:03Z'
updated_date: '2026-12-15T18:24:29Z'
labels:
  - build
  - cli
  - ready-for-agent
dependencies:
  - TASK-60
references:
  - tools/factory/Factory.Cli/Tui/ViewModel.cs
priority: low
ordinal: 71000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
In the 'all' view, doc rows such as research/brownfield-slice-teensypilot are longer than the ID column, so their status, priority and title columns drift right of the task and decision rows. RowColumns (tools/factory/Factory.Cli/Tui/ViewModel.cs) caps the ID column at 24 but RowSpans pads without truncating, so longer IDs overflow. Seen 2026-12-14.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Every row's status, priority and title start at the same column, whatever the ID length
- [x] #2 An ID longer than the column is shortened with an ellipsis; the full ID stays in the detail pane
- [x] #3 A unit test covers a mix of short and over-long IDs
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
RowSpans cuts an ID longer than the column (max 24) to width-1 chars plus …; the heading keeps the full ID. Test: Long_ids_are_cut_so_every_row_lines_up.
<!-- SECTION:NOTES:END -->
