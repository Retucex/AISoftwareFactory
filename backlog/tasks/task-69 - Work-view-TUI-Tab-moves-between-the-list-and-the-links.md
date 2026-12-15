---
id: TASK-69
title: 'Work view TUI: Tab moves between the list and the links'
status: Done
assignee: []
created_date: '2026-12-15T20:54:58Z'
updated_date: '2026-12-15T21:05:47Z'
labels:
  - build
  - cli
dependencies:
  - TASK-60
references:
  - tools/factory/Factory.Cli/Tui/ViewApp.cs
priority: low
ordinal: 77000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
In factory view, Tab cycles list → links → text, so a full cycle takes 3 presses. It should take 2: Tab (and Shift+Tab) alternates between the list and the item's text. The links stay reachable with Enter from the list. Asked 2026-12-15.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Tab and Shift+Tab move focus from the list to the text pane and back; from the links they go to the list
- [x] #2 The key legend names the new Tab behaviour
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
OnKey: Tab/Shift+Tab focus the text from the list, the list from anywhere else. Legend: 'Tab list/text'. Checked in tmux.

2026-12-15 owner: Tab cycles list → links, and the text only when it has a scroll bar; links skipped when there are none.

Links list now selects its first row on every redraw: a fresh source selected nothing, so focus showed only on the frame title and Enter did nothing.
<!-- SECTION:NOTES:END -->
