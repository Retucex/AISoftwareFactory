---
id: TASK-50
title: Refresh a workspace's CLAUDE.md and agent docs from newer templates
status: To Do
assignee: []
created_date: '2026-12-14T19:35:01Z'
labels:
  - build
dependencies: []
priority: medium
ordinal: 58000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
A workspace made before a template change keeps the old text: finishing TASK-6.7 needed personal-factory's CLAUDE.md and targets/teensypilot/agents/*.md re-rendered by hand (a script filling the placeholders). Add a command (or a doctor step) that shows the difference between a workspace's rendered files and the current templates and applies it with consent, keeping local edits visible. Finding 9 in knowledge/research/brownfield-slice-teensypilot.md.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 A command lists which rendered files differ from the current templates
- [ ] #2 It can rewrite them, with a diff shown first, without losing local edits silently
- [ ] #3 docs/user-guide.md says how to upgrade a workspace
<!-- AC:END -->
