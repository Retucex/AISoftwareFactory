---
id: TASK-44
title: 'factory tasks-md: generate a change''s tasks.md from Backlog.md'
status: To Do
assignee: []
created_date: '2026-12-14T00:57:10Z'
labels:
  - build
dependencies: []
documentation:
  - >-
    backlog/decisions/decision-8 -
    Backlog.md-is-the-one-record-of-tasks-OpenSpec's-tasks.md-is-generated-from-it.md
priority: medium
ordinal: 52000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
decision-8: Backlog.md is the one record of tasks, and an OpenSpec change's tasks.md is generated from it. Build the command that writes it, in C# (decision-6).

Finds the change's folder through the repo's store (footprint none: targets/<repo>/openspec/changes/<change>; full and specs: the repo's openspec/), reads the Backlog.md tasks labelled with the change name in ordinal order, and rewrites tasks.md whole: one `- [ ]`/`- [x]` line per task with its ID and title, ticked when Done, in the checkbox format openspec list and archive parse. Command name is a placeholder.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Generated tasks.md gives the same tick count in openspec list as the Backlog.md tasks' Done count
- [ ] #2 Rewrites a hand-written tasks.md whole; running it twice changes nothing
- [ ] #3 workflow.md §2 and the tracker doc's close step say when to run it (after slicing, on each close, before archive)
- [ ] #4 Unit and end-to-end tests
<!-- AC:END -->
