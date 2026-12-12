---
id: TASK-27
title: 'Build: token usage report for Claude Code sessions'
status: To Do
assignee: []
created_date: '2026-12-12T02:02:07Z'
labels:
  - build
  - benchmark
dependencies: []
documentation:
  - knowledge/research/benchmarking-token-usage.md
priority: medium
ordinal: 35000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Per session, task and subagent: input, cache write, cache read and output tokens, a cost-weighted total in base-input units, peak and mean context, cache misses (large writes after idle). Claude Code adapter reads ~/.claude/projects JSONL (dedupe by message.id, subagents/ files) and checks totals against the cost-state entry; the per-call row format stays tool-neutral so other adapters can feed it. Isolate the Claude Code part as stack specific. See knowledge/research/benchmarking-token-usage.md.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Report runs over a real session and its subagents
- [ ] #2 Explains or fixes the ~8% gap between transcript sums and cost-state
- [ ] #3 Tool-specific parsing isolated behind a documented row format
<!-- AC:END -->
