---
id: TASK-87
title: Show a spec's tasks through its changes in factory links and view
status: Done
assignee: []
created_date: '2026-12-16T16:43:57Z'
updated_date: '2026-12-19T20:32:11Z'
labels:
  - build
  - cli
  - spec-tasks-in-links
dependencies: []
references:
  - tools/factory/Factory.Cli/Work/WorkGraph.cs
documentation:
  - openspec/specs/links/spec.md
  - openspec/changes/archive/2026-12-19-spec-tasks-in-links/specs/links/spec.md
  - openspec/changes/archive/2026-12-19-spec-tasks-in-links/specs/view/spec.md
modified_files:
  - docs/user-guide.md
  - tools/factory/Factory.Cli/Commands/LinksCommand.cs
  - tools/factory/Factory.Cli/Tui/ViewModel.cs
  - tools/factory/Factory.Cli/Work/WorkGraph.cs
  - tools/factory/Factory.Tests/LinksTests.cs
  - tools/factory/Factory.Tests/ViewModelTests.cs
priority: medium
ordinal: 101000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Today a spec links only to the changes whose deltas touch it; its tasks are one hop further (spec -> change -> tasks labelled with the change name). factory links spec:<id> and the view's spec pane should also list those tasks, each saying which change it came through.

This changes a requirement of the links spec (a new relation in the output, and in --json), so it goes through an OpenSpec change first (CLAUDE.md rule 9).

No drift: the spec-to-task link is derived on every read from the two joins that already exist (task label -> change; change deltas -> spec, from openspec show for active changes and the archived change's specs/ folder names, conventions §5.2). Nothing new is stored: no frontmatter key, no task reference, no field in a spec or change file. A task relabelled, a change archived or a delta removed changes the result on the next read, with nothing to update by hand.

Open for promotion: the relation's name (a new value such as via-change, or relation task with a field naming the change), and whether a new relation value needs a schemaVersion bump for --json readers.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 An OpenSpec change for the links spec is promoted, sliced and archived
- [x] #2 factory links spec:<id> lists the tasks of each change that touches the spec, naming the change for each; --json carries the same
- [x] #3 factory view shows them in a spec's links
- [x] #4 The link is computed from labels and change deltas on each read; no file gains a stored copy of it (checked by a test that relabels a task and sees the link move)
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
A spec's links list the tasks of each change that touches it, under relation task with a via field naming the change; schemaVersion stays 1 because a field is only added. Derived on each read.
<!-- SECTION:NOTES:END -->
