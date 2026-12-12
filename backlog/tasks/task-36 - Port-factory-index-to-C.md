---
id: TASK-36
title: Port factory index to C#
status: To Do
assignee: []
created_date: '2026-12-12T02:59:44Z'
labels:
  - build
dependencies:
  - TASK-35
ordinal: 44000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Port index from the TASK-33 spike (behaviour in tools/factory/index.awk and cmd_index). Turn test-index.sh's cases into xUnit tests: table-driven parser and rule tests, plus end-to-end tests. Fixes TASK-34 bugs 1 and 2 (empty doc skipped, byte-counted description). Decision: decision-6. Research: knowledge/research/factory-cli-language.md.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 factory index goes through the C# binary, with the same output and exit codes
- [ ] #2 Every test-index.sh case is an xUnit test; test-index.sh is removed
- [ ] #3 An empty doc is reported, and the 120-character limit counts characters in any locale
- [ ] #4 index.awk is removed
<!-- AC:END -->
