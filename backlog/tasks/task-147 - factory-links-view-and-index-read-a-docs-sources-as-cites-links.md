---
id: TASK-147
title: factory links, view and index read a doc's sources as cites links
status: To Do
assignee: []
created_date: '2026-12-18T03:35:12Z'
labels:
  - links-cites
  - build
  - cli
dependencies: []
priority: medium
ordinal: 165000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change links-cites (openspec/changes/links-cites/). Fast lane does not apply: it adds requirements to the links, view and index specs.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 links shows cites and cited-by links for sources that resolve to workspace items, not for URLs
- [ ] #2 view shows the same links through the shared join
- [ ] #3 index counts sources as citations and raises no reverse-link warning for them
- [ ] #4 docs/conventions.md §5 defines cites
- [ ] #5 unit and end-to-end tests cover a doc with task and URL sources
- [ ] #6 factory tasks-md links-cites run and factory index passes
<!-- AC:END -->
