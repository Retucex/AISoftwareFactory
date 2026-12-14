---
id: TASK-56
title: 'factory links: a read-only join of an item and its neighbours'
status: Done
assignee: []
created_date: '2026-12-14T20:24:52Z'
updated_date: '2026-12-14T20:32:53Z'
labels:
  - build
  - cli
  - ready-for-agent
dependencies: []
references:
  - knowledge/research/unified-work-view.md
priority: high
ordinal: 64000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Given a task ID, change name, spec id or knowledge doc, print the item and the items linked to it, from the links that resolve today (research §3): change-name and repo labels, parent and dependencies, task references and doc tasks:, idea change:, an active change's specs. Text by default, --json for agents and the TUI (decision-11). Reads go through backlog and openspec JSON, never their files; OKF docs are the factory's own. Reuse LinkCheck's loaders.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 factory links <id> resolves a task, a change, a spec and a knowledge doc, in the workspace store and each targets/<repo>/ store
- [x] #2 Prints each neighbour with the command that opens or updates it in its owning tool
- [x] #3 --json output has a documented, versioned shape the TUI can consume
- [x] #4 Reads Backlog.md and OpenSpec only through their JSON commands
- [x] #5 Unit and end-to-end tests; docs/user-guide.md and the factory usage text updated
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
factory links <id> [--json] [--repo NAME]: tools/factory/Factory.Cli/Work/ (WorkGraph, WorkLoader) and Commands/LinksCommand.cs; JSON shape in docs/user-guide.md §6. Frontmatter gained GetList. Also fixed factory help, which cut off its last lines.
<!-- SECTION:NOTES:END -->
