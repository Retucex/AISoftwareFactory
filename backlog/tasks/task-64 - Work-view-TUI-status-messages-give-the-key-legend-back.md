---
id: TASK-64
title: 'Work view TUI: status messages give the key legend back'
status: To Do
assignee: []
created_date: '2026-12-15T02:38:03Z'
labels:
  - build
  - cli
  - ready-for-agent
dependencies:
  - TASK-60
references:
  - tools/factory/Factory.Cli/Tui/ViewApp.cs
priority: low
ordinal: 72000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
After r the bottom bar shows 'Reloaded.' and keeps it, hiding the key legend until something else calls Say(""). The same holds for the other one-off messages in tools/factory/Factory.Cli/Tui/ViewApp.cs (No earlier item., Only tasks have labels.). Seen 2026-12-14.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 A one-off message clears back to the key legend on the next key press or after a few seconds
- [ ] #2 Reload either shows no message or one that clears the same way
- [ ] #3 Errors a user must read (from Say(why)) stay until the next key press
<!-- AC:END -->
