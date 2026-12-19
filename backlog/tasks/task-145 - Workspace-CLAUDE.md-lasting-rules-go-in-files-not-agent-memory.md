---
id: TASK-145
title: 'Workspace CLAUDE.md: lasting rules go in files, not agent memory'
status: Done
assignee: []
created_date: '2026-12-18T03:10:46Z'
updated_date: '2026-12-19T16:28:40Z'
labels:
  - rules-not-in-memory
dependencies: []
modified_files:
  - templates/workspace/CLAUDE.md
  - CLAUDE.md
  - docs/workflow.md
  - tools/factory/Factory.Tests/MachineCommandTests.cs
priority: medium
ordinal: 163000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change rules-not-in-memory (openspec/changes/rules-not-in-memory/). Fast lane does not apply: it changes a template rule the init spec covers.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 templates/workspace/CLAUDE.md rule 8 covers agent memory as the spec says
- [x] #2 the init end-to-end test checks the rendered CLAUDE.md holds the rule
- [x] #3 docs/workflow.md §1 No handoff notes and this repo's CLAUDE.md say the same
- [x] #4 factory tasks-md rules-not-in-memory run and factory index passes
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Rule 8 of the workspace CLAUDE.md template now covers the agent's own memory: a rule or preference the person gives goes in the workspace's files in the same session, and memory keeps only facts about the person or the machine. docs/workflow.md §1 and this repo's CLAUDE.md rule 2 say the same, and the init end-to-end test checks the rendered rule. One unrelated register test failed once in a parallel run and passed on repeats; it has its own task.
<!-- SECTION:FINAL_SUMMARY:END -->
