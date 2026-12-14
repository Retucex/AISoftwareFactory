---
id: TASK-8
title: Claude Code adapter install step
status: Done
assignee: []
created_date: '2026-12-11T02:07:26Z'
updated_date: '2026-12-14T00:43:15Z'
labels:
  - build
dependencies: []
priority: medium
ordinal: 8000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
adapters/claude-code/: make the skills in the release folder (skills/mattpocock-skills at its pinned sha) available to Claude Code, and wire the workspace context pointer (distribution.md §2, §5). The shared installer only fetches them.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Installs the user-level SessionStart hook, the guard and workspace read access, per the TASK-13 decision
- [x] #2 docs/user-guide.md updated (TASK-32)
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-13: factory adapter claude-code (C#, AdapterCommand) writes user settings: the release's plugin-marketplace skills repos as directory marketplaces with plugins enabled (the settings key must be the marketplace's own name, 'mattpocock'), SessionStart and PreToolUse hooks running the release binary's 'factory hook session-start|guard' (HookCommand), and additionalDirectories from the machine list. --remove takes hooks and plugins out. Guard refuses only new (untracked) factory files, so a team's own docs/adr stays editable. Checked live in print mode with --settings: skills listed as mattpocock-skills:*, hook context loaded from the product repo, guard blocked openspec/ and the agent reported it. adapters/claude-code/README.md, distribution.md §2 §5 §6 and the user guide updated. Open: plugin cache refresh after an upgrade, interactive check (TASK-5).
<!-- SECTION:NOTES:END -->
