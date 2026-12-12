---
id: TASK-36
title: Port factory index to C#
status: Done
assignee: []
created_date: '2026-12-12T02:59:44Z'
updated_date: '2026-12-12T16:52:38Z'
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
- [x] #1 factory index goes through the C# binary, with the same output and exit codes
- [x] #2 Every test-index.sh case is an xUnit test; test-index.sh is removed
- [x] #3 An empty doc is reported, and the 120-character limit counts characters in any locale
- [x] #4 index.awk is removed
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Ported to Factory.Cli: Okf/Frontmatter (reader), Okf/DocCheck (rules), Okf/Registry (tables from conventions §4), Okf/IndexRender, Commands/IndexCommand; Workspace.Resolve and Output (ok/FAIL lines, UTF-8 byte order like LC_ALL=C sort) are shared for later commands. Dispatcher routes index; init calls it through the dispatcher. Parity: byte-identical stdout, exit codes and index.md against the shell version on the test-index fixtures, this repo and an edge set (CRLF, BOM, dot-folders, quotes, comments, tabs, odd lines, block scalars, usage errors). Deliberate differences: an empty doc reports 'no frontmatter' (TASK-34 bug 1), and the 120 limit counts code points (bug 2), each with tests that the shell version fails. Tests: 73 xUnit (table-driven DocCheck/Frontmatter/IndexRender, end-to-end IndexCommand), passing on JIT and AOT builds; test.sh 30/30; AOT publish 0 warnings. index.awk and test-index.sh removed; conventions.md §4 points at Registry.cs.
<!-- SECTION:NOTES:END -->
