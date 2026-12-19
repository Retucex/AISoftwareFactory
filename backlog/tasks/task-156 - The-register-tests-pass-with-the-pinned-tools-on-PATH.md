---
id: TASK-156
title: The register tests pass with the pinned tools on PATH
status: Done
assignee: []
created_date: '2026-12-19T00:10:40Z'
updated_date: '2026-12-19T17:42:32Z'
labels:
  - ready-for-agent
  - cli
dependencies: []
references:
  - groma:registercommand
ordinal: 174000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Fast lane: changes no requirement unless register itself is at fault. Anyone who runs `dotnet test` after `eval "$(tools/factory/factory env)"`, as CLAUDE.md has agents do, gets one failure: RegisterTests.The_tracker_doc_uses_the_workspace_task_prefix. Without the tools on PATH it passes. It fails every time on origin/main at 8525cf1, before TASK-142 and TASK-143. The message is `links: openspec list --all --json failed in <ws>/targets/teensypilot` with code `no_openspec_root`: the test writes a backlog/config.yml, so the index step of register goes on to read a store the test never really created.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 dotnet test passes both with and without the pinned backlog and openspec on PATH
- [x] #2 The task records whether the fault was in the test or in register; if in register, the spec says what it does with a store that has no OpenSpec root
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Fixed by TASK-159. The fault was in the test, not in register: the link check looks for its tools on PATH first, and the test passed the developer's PATH through, so the real openspec ran in place of the stub. No spec change. Verified 2026-12-19 at 51c70b3: dotnet test passes all 582 tests in a shell without factory env and in one with it loaded.
<!-- SECTION:FINAL_SUMMARY:END -->
