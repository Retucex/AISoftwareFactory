---
id: TASK-187
title: factory next, notices, links, index and view work in any folder outside a repo
status: In Progress
assignee: []
created_date: '2026-12-22T20:41:16Z'
updated_date: '2026-12-23T04:59:29Z'
labels:
  - ready-for-agent
  - build
  - work-from-any-folder
dependencies: []
references:
  - groma:workspace
  - groma:repos
  - groma:machine
  - groma:nextcommand
  - groma:noticescommand
  - groma:linkscommand
  - groma:indexcommand
  - groma:viewcommand
documentation:
  - openspec/changes/work-from-any-folder/specs/workspace-lookup/spec.md
  - openspec/changes/work-from-any-folder/specs/next/spec.md
  - openspec/changes/work-from-any-folder/proposal.md
priority: high
ordinal: 205000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change work-from-any-folder. In the folder that holds a person's repos, factory notices, links, index and view fail with 'no factory.yml here or above'; only next falls back, and always to the default workspace, even where the repos below belong to another. One lookup, used by all five, resolves the folder (decision-23). The machine's checkout list can hold entries of workspaces no longer listed and of folders since deleted; those do not count. The lookup runs at session start in a later slice, so it reads only the machine's lists and the repo docs.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 End-to-end tests cover each scenario of the delta spec workspace-lookup and of Next outside any repo in the delta spec next, with a home folder set for the test
- [ ] #2 In a workspace, a registered repo and an unregistered repo, the five commands do what they did before
- [ ] #3 docs/user-guide.md says which workspace each command uses outside a repo, and docs/distribution.md §5 no longer says work never lands in the default workspace
<!-- AC:END -->
