---
id: TASK-147
title: factory links, view and index read a doc's sources as cites links
status: Done
assignee: []
created_date: '2026-12-18T03:35:12Z'
updated_date: '2026-12-19T15:57:57Z'
labels:
  - links-cites
  - build
  - cli
dependencies: []
modified_files:
  - docs/conventions.md
  - docs/user-guide.md
  - openspec/changes/links-cites/proposal.md
  - tools/factory/Factory.Cli/Backlog/LinkReview.cs
  - tools/factory/Factory.Cli/Okf/Frontmatter.cs
  - tools/factory/Factory.Cli/Work/WorkGraph.cs
  - tools/factory/Factory.Cli/Work/WorkLoader.cs
  - tools/factory/Factory.Tests/FrontmatterTests.cs
  - tools/factory/Factory.Tests/LinkReviewTests.cs
  - tools/factory/Factory.Tests/LinksTests.cs
  - tools/factory/Factory.Tests/ViewModelTests.cs
priority: medium
ordinal: 165000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change links-cites (openspec/changes/links-cites/). Fast lane does not apply: it adds requirements to the links, view and index specs.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 links shows cites and cited-by links for sources that resolve to workspace items, not for URLs
- [x] #2 view shows the same links through the shared join
- [x] #3 index counts sources as citations and raises no reverse-link warning for them
- [x] #4 docs/conventions.md §5 defines cites
- [x] #5 unit and end-to-end tests cover a doc with task and URL sources
- [x] #6 factory tasks-md links-cites run and factory index passes
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-19: A source resolves by path, from the doc or the workspace root: tasks and decisions by the ID in the file name, changes (also once archived), specs and docs by folder or path (WorkGraph.Cites). Relations are cites and cited-by; schemaVersion stays 1. Research status warnings are unaffected: only decisions and tasks count there. 543 tests pass against the AOT build.
<!-- SECTION:NOTES:END -->
