---
id: TASK-201
title: factory links works inside a registered repo
status: In Progress
assignee: []
created_date: '2026-12-23T04:24:40Z'
updated_date: '2026-12-23T05:07:18Z'
labels:
  - ready-for-agent
  - build
  - work-from-any-folder
dependencies:
  - TASK-187
references:
  - groma:linkscommand
  - groma:repos
  - groma:workspace
documentation:
  - openspec/changes/work-from-any-folder/specs/links/spec.md
  - openspec/changes/work-from-any-folder/proposal.md
priority: medium
ordinal: 219000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change work-from-any-folder. A session in a registered repo can list its tasks with factory next, but factory links fails there with 'no factory.yml here or above', so an agent cannot follow a task to its specs and decisions. notices, next and index already find the workspace from a repo. links reads only the workspace's own board and stores, and two boards can both have a TASK-1, so in a repo at full an ID must not silently show the workspace's task.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 End-to-end tests cover each scenario of the delta spec links, with real git checkouts at none, specs and full
- [ ] #2 In a repo, --json prints the JSON alone on standard output
- [ ] #3 docs/user-guide.md §6 says what factory links does inside a repo at each footprint
<!-- AC:END -->
