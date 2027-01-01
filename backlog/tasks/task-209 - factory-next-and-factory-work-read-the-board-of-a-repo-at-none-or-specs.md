---
id: TASK-209
title: factory next and factory work read the board of a repo at none or specs
status: Done
assignee: []
created_date: '2026-12-24T03:36:32Z'
updated_date: '2027-01-01T16:31:40Z'
labels:
  - ready-for-agent
  - build
  - short-task-ids
dependencies: []
references:
  - groma:nextcommand
  - groma:workcommand
documentation:
  - openspec/changes/archive/2027-01-01-short-task-ids/specs/next/spec.md
  - openspec/changes/archive/2027-01-01-short-task-ids/specs/work/spec.md
modified_files:
  - docs/conventions.md
  - docs/user-guide.md
  - tools/factory/Factory.Cli/Commands/NextCommand.cs
  - tools/factory/Factory.Cli/Commands/WorkCommand.cs
  - tools/factory/Factory.Cli/Repos.cs
  - tools/factory/Factory.Tests/NextBoardsTests.cs
  - tools/factory/Factory.Tests/WorkTests.cs
priority: high
ordinal: 227000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change short-task-ids. A repo's tasks get an ID of their own only on a board of their own, and an agent starts from next and work, so these must see such a board before anything makes one. A workspace with no such boards behaves as before.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 End-to-end tests cover the scenarios of the next and work deltas, with targets/<repo>/backlog/ made by hand
- [x] #2 A workspace whose repos have no board in targets/ gives the same output as before
- [x] #3 docs/user-guide.md's chapters on next and work, and conventions §5.2, name the boards read
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Repos.TargetBoard finds a board in targets/<repo>/ (null at full and in an older workspace). next lists it beside the workspace's, and matches a change to both boards; in a repo it lists its own board and the workspace's tasks labelled with it. work searches it.
<!-- SECTION:NOTES:END -->
