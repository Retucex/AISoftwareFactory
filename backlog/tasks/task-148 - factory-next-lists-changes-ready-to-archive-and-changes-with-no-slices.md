---
id: TASK-148
title: factory next lists changes ready to archive and changes with no slices
status: Done
assignee: []
created_date: '2026-12-18T03:35:17Z'
updated_date: '2026-12-19T06:27:30Z'
labels:
  - next-archive-ready
  - build
  - cli
dependencies: []
modified_files:
  - docs/conventions.md
  - docs/workflow.md
  - openspec/changes/next-archive-ready/proposal.md
  - openspec/changes/next-archive-ready/specs/next/spec.md
  - skills/factory/SKILL.md
  - templates/workspace/CLAUDE.md
  - tools/factory/Factory.Cli/Backlog/LinkCheck.cs
  - tools/factory/Factory.Cli/Commands/NextCommand.cs
  - tools/factory/Factory.Cli/Okf/Notices.cs
  - tools/factory/Factory.Cli/Program.cs
  - tools/factory/Factory.Tests/NextTests.cs
priority: medium
ordinal: 166000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change next-archive-ready (openspec/changes/next-archive-ready/). Fast lane does not apply: it adds requirements to the next spec.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 next lists active changes whose slices are all Done, using index's finished-change rule, naming openspec archive
- [x] #2 next lists active changes with no labelled task
- [x] #3 end-to-end tests cover both sections and an open slice
- [x] #4 factory tasks-md next-archive-ready run and factory index passes
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-19: next reads change folder names directly (conventions §5.2) and shares the finished-change rule with index (LinkCheck.AllDone). --label limits both sections too, added to the delta spec. 526 tests pass against the AOT build.
<!-- SECTION:NOTES:END -->
