---
id: TASK-19
title: 'factory init: create a workspace'
status: To Do
assignee: []
created_date: '2026-12-12T01:28:01Z'
updated_date: '2026-12-12T02:29:01Z'
labels:
  - build
dependencies: []
documentation:
  - knowledge/research/brownfield-slice-teensypilot.md
priority: high
ordinal: 27000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Script the hand steps from TASK-6.2 (brownfield finding 4): git init, backlog init with the working flags, factory.yml, GLOSSARY.md, knowledge/ and targets/ folders, workspace CLAUDE.md from a new template, then index and doctor. Include a per-workspace Backlog.md task prefix so IDs do not collide across boards (finding 5).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 factory init <path> creates the TASK-6.2 layout when the folder is not a workspace
- [ ] #2 factory init adds the path to the machine list of workspaces; the first entry is the default
- [ ] #3 factory init on an existing workspace (factory.yml present) changes nothing in it and only adds the path
- [ ] #4 Per-workspace Backlog.md task prefix
- [ ] #5 docs/user-guide.md updated (TASK-32)
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-11 (from TASK-13): init also records workspaces on the machine. (1) factory init <path> creates the workspace if the folder is not one yet, and in all cases adds the path to the machine list (~/.config/factory/workspaces); the first entry is the default workspace. (2) It is idempotent: with factory.yml present it creates nothing and only adds the path. (3) Existing personal-factory: run factory init ~/source/repos/personal-factory once, no change in the workspace. (4) Second machine: clone the workspace, run the same command; repo docs match product repos by remote URL, so nothing is per machine.
<!-- SECTION:NOTES:END -->
