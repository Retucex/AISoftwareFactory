---
id: TASK-10
title: Decide how referenced stores get a path on each machine
status: Done
assignee: []
created_date: '2026-12-11T02:07:27Z'
updated_date: '2026-12-16T18:48:52Z'
labels:
  - decision
dependencies: []
priority: medium
ordinal: 10000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
factory.yml stores need a local path; a team or org store referenced from another workspace has none fixed. Options: per-machine override file, or doctor clones referenced workspaces to a known place (distribution.md §3 guess). Owner decides.
<!-- SECTION:DESCRIPTION:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Owner chose the hybrid (decision-14): a referenced store is a git URL with an optional ref; OpenSpec's registry holds its local path; doctor clones into a machine-wide stores folder when missing and reports staleness without pulling. Built by change referenced-stores (TASK-92, TASK-93, TASK-94). Open: the machine-wide layout (TASK-89), id clashes (TASK-90), cloning with the machine's credentials (TASK-91).
<!-- SECTION:FINAL_SUMMARY:END -->
