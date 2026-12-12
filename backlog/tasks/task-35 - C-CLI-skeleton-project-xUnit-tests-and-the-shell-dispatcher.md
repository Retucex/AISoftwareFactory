---
id: TASK-35
title: 'C# CLI skeleton: project, xUnit tests and the shell dispatcher'
status: Done
assignee: []
created_date: '2026-12-12T02:59:44Z'
updated_date: '2026-12-12T16:37:41Z'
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
- [x] #1 dotnet test runs unit and end-to-end tests from the repo root
- [x] #2 The dispatcher runs ported commands in the binary and the rest in shell; test.sh and test-index.sh still pass
- [x] #3 The AOT publish has no trim or AOT warnings
- [x] #4 CLAUDE.md or docs say how to build and test the CLI
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Solution: factory.slnx at the repo root; tools/factory/Factory.Cli (AssemblyName factory, PublishAot, IsAotCompatible, warnings as errors) and Factory.Tests (xUnit 2; FactoryRun runs the binary in a temp HOME and workspace, FACTORY_BIN picks the AOT build). First ported command: version. Dispatcher: a 'ported' list in tools/factory/factory; binary is $FACTORY_BIN or tools/factory/.build/factory (dotnet publish writes there); in a checkout it refuses a build older than its sources. install now copies only the script, index.awk and the binary into the release (not bin/obj). Results: dotnet test 15/15 (JIT and AOT), test-index.sh 31/31, test.sh 30/30, clean AOT publish with 0 warnings; a dispatched call takes about 5 ms. For TASK-37/38: release binaries should land at tools/factory/.build/factory in the release copy, or the dispatcher's lookup changes.
<!-- SECTION:NOTES:END -->
