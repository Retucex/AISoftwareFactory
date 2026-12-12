---
id: TASK-35
title: 'C# CLI skeleton: project, xUnit tests and the shell dispatcher'
status: To Do
assignee: []
created_date: '2026-12-12T02:59:44Z'
labels:
  - build
dependencies: []
ordinal: 43000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Set up tools/factory as a C# solution: a CLI project published with native AOT, an xUnit test project, and a test helper that runs the built binary in a temporary HOME and workspace. tools/factory/factory becomes a dispatcher: a ported command goes to the binary, an unported one still runs in shell. In a checkout, the dispatcher uses a local build. Decision: decision-6. Research: knowledge/research/factory-cli-language.md.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 dotnet test runs unit and end-to-end tests from the repo root
- [ ] #2 The dispatcher runs ported commands in the binary and the rest in shell; test.sh and test-index.sh still pass
- [ ] #3 The AOT publish has no trim or AOT warnings
- [ ] #4 CLAUDE.md or docs say how to build and test the CLI
<!-- AC:END -->
