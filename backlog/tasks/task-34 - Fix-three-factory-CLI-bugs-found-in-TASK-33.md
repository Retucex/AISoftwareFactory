---
id: TASK-34
title: Fix three factory CLI bugs found in TASK-33
status: To Do
assignee: []
created_date: '2026-12-12T02:58:13Z'
updated_date: '2026-12-12T16:52:38Z'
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
- [ ] #1 Each bug has a failing test first, then a fix
- [ ] #2 test-index.sh and test.sh pass
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
decision-6 moves the CLI to C#: TASK-36 fixes bugs 1 and 2, and TASK-39 fixes bug 3. Close this when both are done.

TASK-36 fixed bugs 1 and 2 in the C# port, each with xUnit tests (DocCheckTests: empty.md, long-accents.md, 120-character theory) that the shell version fails. Bug 3 is left for TASK-39.
<!-- SECTION:NOTES:END -->
