---
id: TASK-67
title: Dispatcher falls back to the installed binary in a worktree with no build
status: To Do
assignee: []
created_date: '2026-12-15T03:00:07Z'
labels:
  - build
dependencies: []
references:
  - knowledge/research/parallel-sessions-worktrees.md
priority: medium
ordinal: 75000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Per decision-12. In this repo, a fresh worktree has no tools/factory/.build/factory, so ported commands (next, view, links) stop with 'the CLI is not built'. Fall back to the installed release's binary when the checkout has no build, and say so; keep the stale-build check when a build exists.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Ported commands work in a fresh worktree of this repo without dotnet publish
- [ ] #2 A local build, when present, is still preferred and still checked for staleness
<!-- AC:END -->
