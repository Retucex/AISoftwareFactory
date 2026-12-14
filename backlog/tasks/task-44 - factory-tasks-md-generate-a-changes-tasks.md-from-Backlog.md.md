---
id: TASK-44
title: 'factory tasks-md: generate a change''s tasks.md from Backlog.md'
status: Done
assignee: []
created_date: '2026-12-14T00:57:10Z'
updated_date: '2026-12-14T01:02:05Z'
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
- [x] #1 Generated tasks.md gives the same tick count in openspec list as the Backlog.md tasks' Done count
- [x] #2 Rewrites a hand-written tasks.md whole; running it twice changes nothing
- [x] #3 workflow.md §2 and the tracker doc's close step say when to run it (after slicing, on each close, before archive)
- [x] #4 Unit and end-to-end tests
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
factory tasks-md [--repo NAME] [--workspace DIR] <change> (C#, ported): finds the change in the workspace's openspec/, targets/<repo>/openspec/ or the repo run from (specs); writes '- [x]/[ ] <ID> <title>' per labelled task in ordinal order, done = last status; reads backlog/completed/ too, skips archive; refuses with no labelled tasks; leaves an identical file untouched. Checked against openspec list (1/3 for 1 of 3 Done). workflow.md §2 steps 4-6 and the tracker doc's publish and close steps say when to run it. Board now reads completed/ and IdOrder moved to Board.cs.
<!-- SECTION:FINAL_SUMMARY:END -->
