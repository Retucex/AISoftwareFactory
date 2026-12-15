---
id: TASK-61
title: 'Work view TUI: updates through the owning tools'
status: Done
assignee: []
created_date: '2026-12-14T20:25:10Z'
updated_date: '2026-12-15T18:16:49Z'
labels:
  - build
  - cli
  - ready-for-agent
dependencies:
  - TASK-60
references:
  - knowledge/research/unified-work-view.md
priority: medium
ordinal: 69000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Add the updates research §4 marks Yes, each run through the owning tool's command and the list refreshed after. The TUI never edits a tool's files.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Task: status, add and remove label, assignee, priority, comment, via backlog task edit
- [x] #2 Task archive only with wontfix, behind a confirmation
- [x] #3 OpenSpec: validate a change; archive is shown as a command, not run
- [x] #4 groma: add an element tag
- [x] #5 A failed command shows its error and changes nothing else; docs/user-guide.md updated
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Built in Tui/Updates.cs (testable model: updates, commands, run with take-back on failure) and ViewApp (e key, pick/prompt/confirm dialogs). Checked in a pseudo-terminal on a throwaway board: status, comment, archive as wontfix, and a failed edit (error box, nothing else changed). openspec validate and groma edit --add-tags checked by hand on throwaway stores; not driven through the TUI.
<!-- SECTION:NOTES:END -->
