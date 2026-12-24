---
id: TASK-212
title: >-
  Registering a repo makes its board with a short prefix, and a new workspace
  uses TASK
status: In Progress
assignee: []
created_date: '2026-12-24T03:36:51Z'
updated_date: '2026-12-24T03:47:12Z'
labels:
  - ready-for-agent
  - build
  - short-task-ids
dependencies:
  - TASK-209
  - TASK-210
  - TASK-211
documentation:
  - openspec/changes/short-task-ids/specs/task-ids/spec.md
  - openspec/changes/short-task-ids/specs/register/spec.md
  - openspec/changes/short-task-ids/specs/init/spec.md
priority: high
ordinal: 230000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change short-task-ids. This is what gives a task an ID that names its repo. It comes after the readers, so a board is never made that the commands do not show. Agents are told by the templates where to run backlog, so these change here too.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 End-to-end tests cover the scenarios of the task-ids, register and init deltas
- [ ] #2 Agents are sent to the right folder for a repo's tasks by the workspace CLAUDE.md, templates/task.md and the tracker and domain docs
- [ ] #3 docs/user-guide.md §2 and §3, conventions §2 and GLOSSARY.md describe the boards and the short
<!-- AC:END -->
