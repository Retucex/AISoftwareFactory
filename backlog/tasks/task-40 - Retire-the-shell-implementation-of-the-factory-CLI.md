---
id: TASK-40
title: Retire the shell implementation of the factory CLI
status: Done
assignee: []
created_date: '2026-12-12T02:59:46Z'
updated_date: '2026-12-17T21:14:34Z'
labels:
  - build
dependencies:
  - TASK-39
priority: high
ordinal: 48000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
When every command is ported, cut tools/factory/factory down to the shim (or remove it if the bootstrap covers it), and update distribution.md, user-guide.md, CLAUDE.md (Tools) and the conventions doc. Decision: decision-6. Research: knowledge/research/factory-cli-language.md.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 No shell command bodies or awk remain in tools/factory
- [x] #2 Docs no longer describe the CLI as POSIX shell
- [x] #3 All tests pass on Linux in CI (macOS and Windows: TASK-41)
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Help, unknown commands and the planned-command stubs moved into the binary (Program.cs). A release's bin/factory now links straight to the binary on every OS; tools/factory/factory is a checkout-only shim that picks the build (FACTORY_BIN, local publish with the stale check skipped for env/version, else the installed release; pre-TASK-40 releases still get the ported-list check). bootstrap.sh reads the lockfile with node and runs the downloaded binary directly; release/write-lock.sh uses sed in place of awk. Docs: CLAUDE.md Tools, distribution.md §1 and §2. user-guide.md and conventions.md never described the CLI as shell, so no change. Tests: 414 pass (JIT and AOT), network install passes.

CI on b711765: ci and bootstrap pass on Linux (x64, arm64). AC 3 narrowed to Linux at the owner's request; macOS and Windows CI moved to TASK-41.
<!-- SECTION:NOTES:END -->
