---
id: TASK-39
title: Port factory doctor, install, env and init to C#
status: To Do
assignee: []
created_date: '2026-12-12T02:59:45Z'
labels:
  - build
dependencies:
  - TASK-36
  - TASK-38
ordinal: 47000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Port the remaining shell commands. Read factory.yml and the lockfile with a real YAML parse, and drop the flat-subset limit from the lockfile header. Read JSON with source-generated System.Text.Json instead of node -e. env gains --shell pwsh. Init's template rendering fixes TASK-34 bug 3. Port test.sh's cases to end-to-end xUnit tests; the network-bound install tests stay opt-in. Decision: decision-6. Research: knowledge/research/factory-cli-language.md.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 doctor, install, env, init and version run in the C# binary with today's output and exit codes
- [ ] #2 Every test.sh case is an xUnit test, and test.sh is removed
- [ ] #3 factory init --name 'R&D' writes R&D, and a name with | works
- [ ] #4 factory env --shell pwsh prints PowerShell lines
<!-- AC:END -->
