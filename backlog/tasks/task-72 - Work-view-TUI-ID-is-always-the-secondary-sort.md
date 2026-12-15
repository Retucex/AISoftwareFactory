---
id: TASK-72
title: 'Work view TUI: ID is always the secondary sort'
status: Done
assignee: []
created_date: '2026-12-15T21:08:00Z'
updated_date: '2026-12-15T21:08:04Z'
labels:
  - build
  - cli
dependencies:
  - TASK-60
references:
  - tools/factory/Factory.Cli/Tui/ViewModel.cs
priority: low
ordinal: 80000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Asked 2026-12-15: sorting by status, title, priority or updated breaks ties by ID, not board order.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Ties under every sort but board and ID order by ID, ascending even when reversed
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
ViewModel.Sorted: primary key OrderBy/OrderByDescending per Reversed, then ThenBy(Id, IdOrder). Board and ID sorts reverse the whole list. Test: Ties_sort_by_id_ascending_even_when_reversed.
<!-- SECTION:NOTES:END -->
