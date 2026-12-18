---
id: TASK-145
title: 'Workspace CLAUDE.md: lasting rules go in files, not agent memory'
status: To Do
assignee: []
created_date: '2026-12-18T03:10:46Z'
labels:
  - rules-not-in-memory
dependencies: []
priority: medium
ordinal: 163000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change rules-not-in-memory (openspec/changes/rules-not-in-memory/). Fast lane does not apply: it changes a template rule the init spec covers.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 templates/workspace/CLAUDE.md rule 8 covers agent memory as the spec says
- [ ] #2 the init end-to-end test checks the rendered CLAUDE.md holds the rule
- [ ] #3 docs/workflow.md §1 No handoff notes and this repo's CLAUDE.md say the same
- [ ] #4 factory tasks-md rules-not-in-memory run and factory index passes
<!-- AC:END -->
