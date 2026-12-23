---
id: TASK-198
title: Repos with no origin work everywhere, and a moved one can be recorded again
status: In Progress
assignee: []
created_date: '2026-12-23T04:20:49Z'
updated_date: '2026-12-23T05:23:28Z'
labels:
  - ready-for-agent
  - build
  - easier-registration
dependencies:
  - TASK-187
  - TASK-191
references:
  - groma:repos
  - groma:machine
  - groma:registercommand
  - groma:hookcommand
  - groma:noticescommand
  - groma:nextcommand
  - groma:indexcommand
  - groma:mapcommand
  - groma:tasksmdcommand
documentation:
  - openspec/changes/easier-registration/specs/repo-lookup/spec.md
  - openspec/changes/easier-registration/specs/hook/spec.md
  - openspec/changes/easier-registration/specs/register/spec.md
  - openspec/changes/easier-registration/specs/map/spec.md
  - openspec/changes/easier-registration/specs/index/spec.md
  - openspec/changes/easier-registration/proposal.md
priority: medium
ordinal: 216000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change easier-registration, building point 4 of decision-23. A repo with no origin registers, but then factory next says it is unregistered and the hooks and the guard ignore it, because repos are found by their origin URL only. This slice finds them by the checkout recorded on the machine, worktrees included, in one lookup that the hooks, the guard and every command share. When the folder moves, factory register <path> --name <repo> records the new path. It waits for TASK-187 and TASK-191, which change where commands and hooks look for the workspace.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 End-to-end tests with real git repos (one with no origin, a worktree of it, and one moved) cover each scenario of the repo-lookup and hook deltas
- [ ] #2 End-to-end tests cover each scenario of Checkout recorded again, Nothing overwritten, Repo found by name or checkout, and Gained origin reported
- [ ] #3 docs/user-guide.md §3, docs/conventions.md §2.3, docs/distribution.md §5 and the register skill say how a repo with no origin is found and what to do when it moves
<!-- AC:END -->
