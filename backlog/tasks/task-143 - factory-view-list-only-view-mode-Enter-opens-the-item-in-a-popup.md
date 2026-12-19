---
id: TASK-143
title: 'factory view: list-only view mode, Enter opens the item in a popup'
status: Done
assignee: []
created_date: '2026-12-18T02:49:32Z'
updated_date: '2026-12-19T00:10:40Z'
labels:
  - view-list-mode
  - build
  - cli
dependencies: []
priority: medium
ordinal: 161000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Add a second view mode to factory view. The right panel (links and text) is gone and the list takes the full width; pressing Enter on an item opens it in a popup that still takes most of the screen. The current two-pane view stays available.

This adds behaviour the view spec does not describe yet (it has no requirement for the two-pane layout or for Enter), so it adds a requirement: promote it to an OpenSpec change before building (docs/workflow.md §2).

Starting point: tools/factory/Factory.Cli/Tui/ViewApp.cs. In the two-pane view, Enter on the list moves to the links, and Esc asks before quitting.

> [!question] Guess
> The popup shows what the right panel shows today (heading, links, text), and Esc closes it back to the list on the same item.

To settle in the proposal: how to switch modes (a key, an option, or both), whether the choice is remembered, which mode is the default, and what following a link inside the popup does.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 In list-only mode the list takes the full width and there is no right panel
- [x] #2 Enter opens the selected item in a popup with its heading, links and text
- [x] #3 Esc closes the popup, with the same item still selected
- [x] #4 The two-pane view works as before
- [x] #5 The proposal settles how to switch modes, the default, whether the choice is remembered, and following links in the popup
- [x] #6 Tests cover both modes, and docs/user-guide.md describes the keys
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Change view-list-mode. v switches factory view between two panes and the list alone; --list starts with the list. In list-only mode Enter opens the item in a popup, which is the detail pane drawn over the list, so links, Backspace, updates, groma and live reload work in it. ViewAppTests run the real screen without a terminal; the AOT build was also driven in tmux. The choices the task left open (v and --list, two panes by default, mode not remembered, Esc lands on the item last shown) are marked as guesses in the proposal.
<!-- SECTION:FINAL_SUMMARY:END -->
