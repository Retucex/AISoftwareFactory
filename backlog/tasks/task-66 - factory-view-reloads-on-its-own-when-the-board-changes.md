---
id: TASK-66
title: factory view reloads on its own when the board changes
status: Done
assignee: []
created_date: '2026-12-15T03:00:06Z'
updated_date: '2026-12-15T21:11:53Z'
labels:
  - build
dependencies: []
references:
  - knowledge/research/parallel-sessions-worktrees.md
priority: low
ordinal: 74000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Per decision-12. Today the view reloads only on r. Reload when board files change in any location the view reads, without heavy polling.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 An edit made from another session shows up without pressing r
- [x] #2 Idle cost stays low (no busy polling of git)
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Work/BoardWatch.cs: FileSystemWatcher (inotify/FSEvents/ReadDirectoryChangesW, no polling) on backlog/, knowledge/, and each store's openspec/, groma/, .groma/ (BoardWatch.Folders); debounced 300 ms; editor scratch files ignored; buffer overflow counts as a change; out of watches falls back to r. ViewApp.Changed reloads off the UI thread, waits while an update runs or a dialog is open, keeps selection, link row, text scroll and a shown reference. Checked in tmux: backlog task edit from another shell showed in the view without r; idle, no backlog runs and ~2% CPU. When TASK-65 adds worktrees and branches, add their folders (and the refs) to BoardWatch.Folders. Tests: BoardWatchTests.
<!-- SECTION:NOTES:END -->
