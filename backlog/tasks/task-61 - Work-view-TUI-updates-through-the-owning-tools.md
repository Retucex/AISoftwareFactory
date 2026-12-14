---
id: TASK-61
title: 'Work view TUI: updates through the owning tools'
status: To Do
assignee: []
created_date: '2026-12-14T20:25:10Z'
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
- [ ] #1 Task: status, add and remove label, assignee, priority, comment, via backlog task edit
- [ ] #2 Task archive only with wontfix, behind a confirmation
- [ ] #3 OpenSpec: validate a change; archive is shown as a command, not run
- [ ] #4 groma: add an element tag
- [ ] #5 A failed command shows its error and changes nothing else; docs/user-guide.md updated
<!-- AC:END -->
