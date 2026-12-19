---
id: TASK-149
title: 'Workspace CLAUDE.md template: start points'
status: Done
assignee: []
created_date: '2026-12-18T03:35:19Z'
updated_date: '2026-12-19T16:03:10Z'
labels:
  - start-points-template
dependencies:
  - TASK-147
  - TASK-148
modified_files:
  - templates/workspace/CLAUDE.md
  - tools/factory/Factory.Tests/MachineCommandTests.cs
  - openspec/changes/start-points-template/proposal.md
priority: medium
ordinal: 167000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change start-points-template (openspec/changes/start-points-template/). Fast lane does not apply: it changes a template rule the init spec covers.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 templates/workspace/CLAUDE.md has the start-points table as the spec says
- [x] #2 the init end-to-end test checks the rendered table
- [x] #3 factory tasks-md start-points-template run and factory index passes
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-19: The hook prints the workspace CLAUDE.md in a registered repo, so the table shows there too; the owner chose to keep it (7,280 of 10,000 characters). No code changed. 543 tests pass against the AOT build.
<!-- SECTION:NOTES:END -->
