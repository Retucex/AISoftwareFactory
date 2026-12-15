---
id: TASK-67
title: Dispatcher falls back to the installed binary in a worktree with no build
status: Done
assignee: []
created_date: '2026-12-15T03:00:07Z'
updated_date: '2026-12-15T21:29:01Z'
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
- [x] #1 Ported commands work in a fresh worktree of this repo without dotnet publish
- [x] #2 A local build, when present, is still preferred and still checked for staleness
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Dispatcher: in a checkout with no .build/factory and no FACTORY_BIN, it borrows $FACTORY_RELEASE (else FACTORY_HOME/<lock version>)'s binary and says so on stderr. If that release's own dispatcher does not list the command in ported (an older release), it stops and says to build. The stale check runs only on a local build. Tests: DispatcherFallbackTests (6). Exploratory: a fresh git worktree with the installed 0.1.1 gives 'predates next' for next and runs version; with FACTORY_RELEASE at a release holding the current binary, next and links work.
<!-- SECTION:NOTES:END -->
