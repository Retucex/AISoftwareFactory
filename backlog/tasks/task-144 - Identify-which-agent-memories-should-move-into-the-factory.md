---
id: TASK-144
title: Identify which agent memories should move into the factory
status: Done
assignee: []
created_date: '2026-12-18T03:04:04Z'
updated_date: '2026-12-18T03:09:22Z'
labels: []
dependencies: []
priority: medium
ordinal: 162000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Claude Code keeps memory per machine and per project path, so feedback the owner gives on one machine does not reach sessions on another (or another harness). The TASK-143 session on the laptop loaded none of the desktop memories (knowledge/research/session-load-task-143.md). Rules that hold for every session belong in files the repo carries: CLAUDE.md, docs/workflow.md, docs/conventions.md, templates, or a workspace board.

Go through the memories on each of the owner's machines and, for each, decide: move it into the toolkit (and where), move it to a workspace (product-specific ones, such as the TeensyPilot one, go to that workspace), keep it as a personal or machine-local memory, or drop it because the repo already says it. Then decide whether the factory should say how new memories get promoted (a rule, a /factory-retro step, or a doctor check), as input to TASK-141.

> [!question] Guess
> Some desktop memories may already be covered (tasks-before-work is recorded as decision-4 and in docs/workflow.md §1), so the work may be mostly deleting and a few moves.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Each memory on the owner's machines has a verdict: move to toolkit (with target file), move to a workspace, keep as memory, or drop
- [x] #2 Memories marked move are in their target files and removed from memory
- [x] #3 A recommendation on how future memories get promoted is recorded in TASK-141 or a research doc
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Desktop memories (5), all moved out of memory on 2026-12-17:
- tasks-before-work: dropped, docs/workflow.md §1 "Tasks first" and decision-4 already say it.
- toolkit-findings-scope: dropped, docs/workflow.md §1 "Findings go where they recur" already says it. Left out its extra test (was the owner already told in chat?).
- user-guide-upkeep: moved to CLAUDE.md, Conventions.
- checkout-cli-vs-release: moved to CLAUDE.md, Working on the factory CLI.
- teensypilot-is-a-factory-test: moved to the personal-factory workspace, knowledge/repos/teensypilot.md "Why the work is done" (not the TeensyPilot repo: workspace rule 5 keeps the factory out of product files).

Left: the laptop memories (AC 1), and how future memories get promoted (AC 3).

Laptop memory for this repo is empty (owner, 2026-12-17). Promotion recommendation recorded in TASK-141 notes.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Sorted the desktop memories: two dropped as already in docs/workflow.md §1, two moved into CLAUDE.md, one moved to the personal-factory TeensyPilot repo doc. The laptop had none. A recommendation for promoting future memories is in TASK-141.
<!-- SECTION:FINAL_SUMMARY:END -->
