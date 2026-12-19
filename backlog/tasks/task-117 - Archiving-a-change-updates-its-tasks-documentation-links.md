---
id: TASK-117
title: Archiving a change updates its tasks' documentation links
status: Done
assignee: []
created_date: '2026-12-17T19:44:42Z'
updated_date: '2026-12-19T20:28:11Z'
labels:
  - build
  - cli
  - relink-archived-change
dependencies: []
documentation:
  - knowledge/research/onboarding-slice-teensypilot.md
  - >-
    openspec/changes/archive/2026-12-19-relink-archived-change/specs/index/spec.md
  - >-
    openspec/changes/archive/2026-12-19-relink-archived-change/specs/relink/spec.md
modified_files:
  - docs/conventions.md
  - docs/user-guide.md
  - docs/workflow.md
  - skills/factory/SKILL.md
  - tools/factory/Factory.Cli/Backlog/Board.cs
  - tools/factory/Factory.Cli/Backlog/LinkCheck.cs
  - tools/factory/Factory.Cli/Commands/IndexCommand.cs
  - tools/factory/Factory.Cli/Commands/NextCommand.cs
  - tools/factory/Factory.Cli/Commands/TasksMdCommand.cs
  - tools/factory/Factory.Cli/Program.cs
  - tools/factory/Factory.Cli/Tui/Updates.cs
  - tools/factory/Factory.Tests/LinkCheckTests.cs
  - tools/factory/Factory.Tests/NextTests.cs
  - tools/factory/Factory.Tests/UpdatesTests.cs
  - tools/factory/Factory.Cli/Backlog/TaskDocs.cs
  - tools/factory/Factory.Cli/Commands/RelinkCommand.cs
  - tools/factory/Factory.Tests/RelinkTests.cs
ordinal: 135000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
openspec archive moves changes/<name>/ to changes/archive/<date>-<name>/, and each slice's documentation: still points at the old path; factory index --check does not notice (onboarding finding 3).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 After a change is archived, one documented step points its tasks' documentation: links at the archive path, with no hand edits
- [x] #2 factory index reports a task's documentation path that doesn't exist
- [x] #3 An end-to-end test archives a change and finds no stale link
- [x] #4 docs/workflow.md §2 says whether to archive on the change's branch or after the merge
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Seen again at full: archiving clamp-stick-pulses in TeensyPilot (PR #4) left TASK-13's link stale; fixed by hand with backlog task edit --doc. Onboarding finding 12 also asks whether archiving belongs on the change's branch before merge.

factory relink <change> moves tasks' documentation links to the archive folder; factory index warns about documentation that does not exist (it found 21 stale links on this board, now fixed). Archive on the change's branch when the change lives in the product repo, after the last merge otherwise (workflow §2.6).
<!-- SECTION:NOTES:END -->
