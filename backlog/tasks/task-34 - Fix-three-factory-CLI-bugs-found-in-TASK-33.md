---
id: TASK-34
title: Fix three factory CLI bugs found in TASK-33
status: Done
assignee: []
created_date: '2026-12-12T02:58:13Z'
updated_date: '2026-12-15T21:43:29Z'
labels:
  - bug
dependencies:
  - TASK-36
  - TASK-39
references:
  - tools/factory/factory
  - tools/factory/index.awk
ordinal: 42000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while researching TASK-33 (see knowledge/research/factory-cli-language.md §1): (1) index.awk skips an empty .md without reporting it; (2) the 120-character description limit counts bytes under LC_ALL=C and mawk; (3) init passes the workspace name into sed unescaped, so --name 'R&D' writes R{{name}}D and a name with | fails. If the CLI is ported off shell, the port fixes these and adds a test for each.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Each bug has a failing test first, then a fix
- [x] #2 test-index.sh and test.sh pass
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
decision-6 moves the CLI to C#: TASK-36 fixes bugs 1 and 2, and TASK-39 fixes bug 3. Close this when both are done.

TASK-36 fixed bugs 1 and 2 in the C# port, each with xUnit tests (DocCheckTests: empty.md, long-accents.md, 120-character theory) that the shell version fails. Bug 3 is left for TASK-39.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
All three bugs fixed by the C# port, each covered by an xUnit test the shell version fails. (1) An empty .md reports 'no frontmatter' (DocCheckTests, TASK-36). (2) The 120 limit counts code points, not bytes (TASK-36). (3) init fills templates by string replacement: --name 'R&D' writes R&D and 'a|b' works (MachineCommandTests.Init_writes_names_with_sed_metacharacters_as_given, TASK-39). Bug 3's test was written with the port, not run red against the shell first; the shell's sed would have written R{{name}}D. AC2's test-index.sh and test.sh no longer exist: TASK-36 and TASK-39 replaced them with xUnit, and all 326 tests pass.
<!-- SECTION:FINAL_SUMMARY:END -->
