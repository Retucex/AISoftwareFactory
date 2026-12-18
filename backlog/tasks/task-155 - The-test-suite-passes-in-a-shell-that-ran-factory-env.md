---
id: TASK-155
title: The test suite passes in a shell that ran factory env
status: To Do
assignee: []
created_date: '2026-12-18T05:02:19Z'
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
- [ ] #1 dotnet test passes both with and without factory env evaluated in the shell
- [ ] #2 End-to-end tests never run an installed backlog, openspec or groma, except under FACTORY_NETWORK_TESTS
<!-- AC:END -->
