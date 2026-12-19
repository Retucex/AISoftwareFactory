---
id: TASK-155
title: The test suite passes in a shell that ran factory env
status: Done
assignee: []
created_date: '2026-12-18T05:02:19Z'
updated_date: '2026-12-19T17:42:32Z'
labels:
  - bug
  - cli
dependencies: []
references:
  - groma:linkcheck
ordinal: 173000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Fast lane: no requirement changes. CLAUDE.md has agents prefix commands with factory env, and dotnet test then fails: RegisterTests.The_tracker_doc_uses_the_workspace_task_prefix finds the real openspec on PATH instead of the stub, and the stub's store is no OpenSpec root. FactoryRun passes the developer's PATH through to the binary under test.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 dotnet test passes both with and without factory env evaluated in the shell
- [x] #2 End-to-end tests never run an installed backlog, openspec or groma, except under FACTORY_NETWORK_TESTS
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Fixed by TASK-159: FactoryRun gives every run a PATH without backlog, openspec, groma or factory (ToolFreePath). Only NetworkInstallTests, under FACTORY_NETWORK_TESTS=1, installs and runs the real ones. Verified 2026-12-19 at 51c70b3: dotnet test passes all 582 tests in a shell without factory env and in one with it loaded.
<!-- SECTION:FINAL_SUMMARY:END -->
