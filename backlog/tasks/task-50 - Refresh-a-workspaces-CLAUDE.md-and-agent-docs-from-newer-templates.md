---
id: TASK-50
title: Refresh a workspace's CLAUDE.md and agent docs from newer templates
status: Done
assignee: []
created_date: '2026-12-14T19:35:01Z'
updated_date: '2026-12-15T17:53:26Z'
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
- [x] #1 A command lists which rendered files differ from the current templates
- [x] #2 It can rewrite them, with a diff shown first, without losing local edits silently
- [x] #3 docs/user-guide.md says how to upgrade a workspace
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
New factory refresh (C#): lists the workspace CLAUDE.md and footprint-none agents/ docs that differ from the current templates (--check), shows a diff and asks before each change, --yes applies only safe ones. init and register record each render's git blob in .factory/rendered; refresh three-way merges local edits against it (git merge-file), writes conflict markers only with consent, and never touches files with uncommitted changes. Documented in user-guide §8, distribution §4/§6, conventions §2.3. Rendering moved to Rendered.cs, shared with register. Per-machine absolute paths in rendered files remain (TASK-10).
<!-- SECTION:FINAL_SUMMARY:END -->
