---
id: TASK-201
title: factory links works inside a registered repo
status: Done
assignee: []
created_date: '2026-12-23T04:24:40Z'
updated_date: '2026-12-23T05:33:00Z'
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
  - openspec/changes/archive/2026-12-23-work-from-any-folder/specs/links/spec.md
  - openspec/changes/archive/2026-12-23-work-from-any-folder/proposal.md
modified_files:
  - docs/user-guide.md
  - tools/factory/Factory.Cli/Commands/LinksCommand.cs
  - tools/factory/Factory.Tests/LinksRepoTests.cs
  - tools/factory/Factory.Tests/WorkspaceLookupTests.cs
priority: medium
ordinal: 219000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change work-from-any-folder. A session in a registered repo can list its tasks with factory next, but factory links fails there with 'no factory.yml here or above', so an agent cannot follow a task to its specs and decisions. notices, next and index already find the workspace from a repo. links reads only the workspace's own board and stores, and two boards can both have a TASK-1, so in a repo at full an ID must not silently show the workspace's task.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 End-to-end tests cover each scenario of the delta spec links, with real git checkouts at none, specs and full
- [x] #2 In a repo, --json prints the JSON alone on standard output
- [x] #3 docs/user-guide.md §6 says what factory links does inside a repo at each footprint
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
In a registered repo, factory links reads the workspace that registers it and names its folder first (standard error with --json). At full it refuses a task or decision ID and names the backlog command and --workspace; an ID on neither board is refused by its form, unless another item has that name (a change named phase-2). At specs and full, a name not found says the repo's own openspec/ is not read. An unregistered repo, or one with no origin, fails and names factory register. Tests: LinksRepoTests, with real git checkouts and stub backlog and openspec; full suite 852 passed, on the build and on the AOT binary.
<!-- SECTION:NOTES:END -->
