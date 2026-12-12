---
id: TASK-8
title: Claude Code adapter install step
status: To Do
assignee: []
created_date: '2026-12-11T02:07:26Z'
updated_date: '2026-12-12T02:29:01Z'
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
- [ ] #1 Installs the user-level SessionStart hook, the guard and workspace read access, per the TASK-13 decision
- [ ] #2 docs/user-guide.md updated (TASK-32)
<!-- AC:END -->
