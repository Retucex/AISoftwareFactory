---
id: TASK-200
title: factory register --all registers the repos a person picks from a folder
status: In Progress
assignee: []
created_date: '2026-12-23T04:20:50Z'
updated_date: '2026-12-23T05:04:41Z'
labels:
  - ready-for-agent
  - build
  - easier-registration
dependencies:
  - TASK-199
references:
  - groma:registercommand
  - groma:repos
  - groma:program
documentation:
  - openspec/changes/easier-registration/specs/register/spec.md
  - openspec/changes/easier-registration/proposal.md
priority: medium
ordinal: 218000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change easier-registration. On a new machine with a folder of many repos, a person registers them one command at a time. Such a folder also holds other people projects, so the list starts with nothing ticked, and without a terminal the command only lists the repos unless --yes is given. It waits for --no-map so that a whole folder can be registered without maps in one go.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 End-to-end tests cover each scenario of Folder of repos registered, on a folder that also holds a workspace, a worktree, a nested repo and a repo already registered
- [ ] #2 A test registers a folder with --all --yes --no-map and finds every file in the repos as before
- [ ] #3 docs/user-guide.md §3 and the register skill describe registering a folder, and the usage text names --all and --yes
<!-- AC:END -->
