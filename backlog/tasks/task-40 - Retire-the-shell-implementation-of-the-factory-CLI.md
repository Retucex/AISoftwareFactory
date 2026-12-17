---
id: TASK-40
title: Retire the shell implementation of the factory CLI
status: To Do
assignee: []
created_date: '2026-12-12T02:59:46Z'
updated_date: '2026-12-17T19:44:21Z'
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
- [ ] #1 No shell command bodies or awk remain in tools/factory
- [ ] #2 Docs no longer describe the CLI as POSIX shell
- [ ] #3 All tests pass on Linux, macOS and Windows in CI
<!-- AC:END -->
