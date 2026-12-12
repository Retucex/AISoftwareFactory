---
id: TASK-19
title: 'factory init: create a workspace'
status: Done
assignee: []
created_date: '2026-12-12T01:28:01Z'
updated_date: '2026-12-12T02:42:11Z'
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
- [x] #1 factory init <path> creates the TASK-6.2 layout when the folder is not a workspace
- [x] #2 factory init adds the path to the machine list of workspaces; the first entry is the default
- [x] #3 factory init on an existing workspace (factory.yml present) changes nothing in it and only adds the path
- [x] #4 Per-workspace Backlog.md task prefix
- [x] #5 docs/user-guide.md updated (TASK-32)
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-11 (from TASK-13): init also records workspaces on the machine. (1) factory init <path> creates the workspace if the folder is not one yet, and in all cases adds the path to the machine list (~/.config/factory/workspaces); the first entry is the default workspace. (2) It is idempotent: with factory.yml present it creates nothing and only adds the path. (3) Existing personal-factory: run factory init ~/source/repos/personal-factory once, no change in the workspace. (4) Second machine: clone the workspace, run the same command; repo docs match product repos by remote URL, so nothing is per machine.

2026-12-11: built. factory init [--kind] [--name] [--prefix] <folder> in tools/factory/factory, templates in templates/workspace/ (factory.yml, GLOSSARY.md, CLAUDE.md), 16 new checks in tools/factory/test.sh (27 pass). Default task prefix is the name's initials (personal-factory -> pf); letters only, Backlog.md's reserved words refused. Refuses a non-empty folder without factory.yml, so it cannot turn a product repo into a workspace. Leaves the first commit to the person. Team and org kinds get architecture/ but no own OpenSpec store yet (guess: left for when a team workspace is first needed). personal-factory listed with factory init on this machine, unchanged; it keeps task_prefix task, so its IDs still collide with the toolkit's until renumbered.

2026-12-11, open items fixed: (1) team and org workspaces are now their own OpenSpec store: init runs openspec store setup <name> at the root right after git init (OpenSpec only sets up a store in a git-only folder) and lists it in factory.yml stores with path: ., so doctor registers it on each machine; 2 more checks, 29 pass. (2) personal-factory renumbered to task_prefix pf (its commit fd2d743): files, ids, dependencies, body mentions and the change's tasks.md; toolkit references stay TASK-n. Done with a one-off script because Backlog.md has no renumber command.
<!-- SECTION:NOTES:END -->
