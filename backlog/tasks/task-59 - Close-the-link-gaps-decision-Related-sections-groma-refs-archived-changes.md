---
id: TASK-59
title: 'Close the link gaps: decision Related sections, groma refs, archived changes'
status: Done
assignee: []
created_date: '2026-12-14T20:25:03Z'
updated_date: '2026-12-15T18:05:44Z'
labels:
  - docs
  - cli
  - ready-for-agent
dependencies:
  - TASK-56
references:
  - knowledge/research/unified-work-view.md
priority: medium
ordinal: 67000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Research §3 found three links today's data cannot draw, each with a workaround that needs nothing upstream. Write each into conventions first, then teach factory links to read it.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Conventions: a decision lists its tasks and change in a fixed ## Related section; factory links reads it from backlog decision view --json content
- [x] #2 Conventions: a task names a groma element in references in one fixed form (e.g. groma:<element-id>); factory links shows it and checks it with groma view <id> --plain
- [x] #3 Conventions: the read-only exception to read an archived change's specs/ folder names is written down; factory links shows an archived change's specs
- [x] #4 Conventions §5 says boards/work.base must not be used to edit task properties
- [x] #5 Tests cover the three new links
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
factory links and factory view now draw the three missing links. Decisions: a Related list under ### Related at the end of Context (backlog decision edit writes only its four sections, so a top-level ## Related is not writable through the CLI; flagged as a Guess in conventions §5.1), read from backlog decision view --json, shown both ways; decision-12 carries one. groma: task references groma:<id> or groma:<repo>/<id>, checked once each with groma view <id> --plain (statuses not found, no map, not checked); factory links groma:<ref> lists the tasks naming it; the view shows groma view --plain as its text. Archived changes: specs/ folder names under the archive folder, the third row of the new conventions §5.2 read-only exceptions table (with factory next and the view's cross-branch reads). Conventions §5 says not to edit tasks through boards/work.base. Plain names (specs, elements) now sort by name in link lists; numbered IDs still by number. Tests: unit and end-to-end for all three links, 256 pass on the JIT and AOT builds. User guide §6 updated.
<!-- SECTION:FINAL_SUMMARY:END -->
