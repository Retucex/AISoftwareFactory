---
id: TASK-70
title: 'Work view TUI: Enter on a reference or element link shows its text'
status: Done
assignee: []
created_date: '2026-12-15T20:54:58Z'
updated_date: '2026-12-15T20:56:58Z'
labels:
  - build
  - cli
dependencies:
  - TASK-60
references:
  - tools/factory/Factory.Cli/Tui/ViewApp.cs
  - tools/factory/Factory.Cli/Work/ItemContent.cs
priority: low
ordinal: 78000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Enter on a task, decision, change, spec or doc link jumps to it. Enter on a reference (any file: code, other markdown) or a groma element refuses. It should show the file, or the element, in the text pane instead. Asked 2026-12-15.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Enter on a reference to a file in the workspace shows the file in the text pane: markdown as markdown, other text in a code block
- [x] #2 A web link, a missing file, a folder, a binary file or a path outside the workspace shows a short note instead
- [x] #3 Enter on a groma element link shows its groma view text
- [x] #4 Backspace, or selecting another item, puts the item's own text back
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
ItemContent.ReferenceMarkdown reads the file relative to the workspace (strips #anchor and :line), refuses paths outside it, 512 KiB cap, NUL = binary; .md via DocMarkdown, else a fence longer than any backtick run. ViewApp.Peek shows a Reference or Element link's text (cached via ContentOf), retitles the pane; Backspace or ShowText restores. Tests: A_reference_shows_its_file_or_a_note. Checked in tmux.
<!-- SECTION:NOTES:END -->
