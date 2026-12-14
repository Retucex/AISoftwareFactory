---
id: TASK-59
title: 'Close the link gaps: decision Related sections, groma refs, archived changes'
status: To Do
assignee: []
created_date: '2026-12-14T20:25:03Z'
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
- [ ] #1 Conventions: a decision lists its tasks and change in a fixed ## Related section; factory links reads it from backlog decision view --json content
- [ ] #2 Conventions: a task names a groma element in references in one fixed form (e.g. groma:<element-id>); factory links shows it and checks it with groma view <id> --plain
- [ ] #3 Conventions: the read-only exception to read an archived change's specs/ folder names is written down; factory links shows an archived change's specs
- [ ] #4 Conventions §5 says boards/work.base must not be used to edit task properties
- [ ] #5 Tests cover the three new links
<!-- AC:END -->
