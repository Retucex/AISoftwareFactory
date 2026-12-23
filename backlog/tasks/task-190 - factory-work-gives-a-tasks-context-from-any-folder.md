---
id: TASK-190
title: factory work gives a task's context from any folder
status: In Progress
assignee: []
created_date: '2026-12-22T20:41:18Z'
updated_date: '2026-12-23T05:07:18Z'
labels:
  - ready-for-agent
  - build
  - work-from-any-folder
dependencies:
  - TASK-186
  - TASK-187
references:
  - groma:program
  - groma:repos
  - groma:machine
  - groma:board
  - groma:noticescommand
documentation:
  - openspec/changes/work-from-any-folder/specs/work/spec.md
  - openspec/changes/work-from-any-folder/proposal.md
priority: high
ordinal: 208000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change work-from-any-folder. A session started in one repo that takes a task of another keeps the first one's notices, never sees the second's, and is not told where its code is checked out: only a file in the machine's config says. factory work <task> prints that context, and the workspace's instructions and the /factory skill tell agents to run it before a task. It uses the checkout it runs in when that is the task's repo, as next does, else the recorded one. Task IDs can be the same on two boards.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 End-to-end tests cover each scenario of the delta spec work, with real git checkouts at none, specs and full
- [ ] #2 The hook's output with the template, the new rule included, still passes the size test of TASK-186
- [ ] #3 docs/user-guide.md §4 describes the command, docs/conventions.md §5.2 lists the files it reads, and the usage text names it
- [ ] #4 The groma map has the new command (factory map .)
<!-- AC:END -->
