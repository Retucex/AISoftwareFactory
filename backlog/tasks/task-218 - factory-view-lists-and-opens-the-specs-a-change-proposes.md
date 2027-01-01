---
id: TASK-218
title: factory view lists and opens the specs a change proposes
status: Done
assignee: []
created_date: '2027-01-01T15:47:52Z'
updated_date: '2027-01-01T15:49:45Z'
labels:
  - ready-for-agent
  - build
  - view-proposed-specs
dependencies: []
references:
  - groma:workgraph
  - groma:workloader
  - groma:itemcontent
documentation:
  - openspec/changes/archive/2027-01-01-view-proposed-specs/specs/view/spec.md
  - openspec/changes/archive/2027-01-01-view-proposed-specs/specs/links/spec.md
modified_files:
  - tools/factory/Factory.Cli/Work/WorkGraph.cs
  - tools/factory/Factory.Cli/Work/WorkLoader.cs
  - tools/factory/Factory.Cli/Work/WorkReader.cs
  - tools/factory/Factory.Cli/Work/ItemContent.cs
  - tools/factory/Factory.Tests/LinksTests.cs
  - tools/factory/Factory.Tests/ViewAppTests.cs
  - tools/factory/Factory.Tests/ViewModelTests.cs
  - docs/user-guide.md
  - docs/conventions.md
priority: high
ordinal: 236000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change view-proposed-specs. Someone reviewing the new specs of an active change cannot read them in the view: the specs list leaves them out, and following the change's link says the spec is not in this workspace.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Each scenario of the delta specs has a test
- [x] #2 The user guide and the conventions' table of file reads cover proposed specs
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
The specs list holds the specs active changes add, with the status proposed; they open with the change's delta as text, from the list or from a link. Their open command shows the change. Tried on personal-factory's stream-deck-baseline.
<!-- SECTION:FINAL_SUMMARY:END -->
