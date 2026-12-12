---
id: TASK-27
title: 'Build: token usage report for Claude Code sessions'
status: Done
assignee: []
created_date: '2026-12-12T02:02:07Z'
updated_date: '2026-12-12T19:01:24Z'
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
- [x] #1 Report runs over a real session and its subagents
- [x] #2 Explains or fixes the ~8% gap between transcript sums and cost-state
- [x] #3 Tool-specific parsing isolated behind a documented row format
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-12: built as factory usage (C#, ported in the dispatcher). Layout: tool-neutral TSV rows (Usage/UsageRow.cs), Claude Code adapter (Usage/ClaudeCode/SessionLog.cs, stack specific), report from rows only (Usage/UsageReport.cs), model rates (Usage/ModelRates.cs, stack specific). Documented in docs/usage-report.md. AC1: ran on this session (9205fda7) with a real Explore/Haiku subagent, and on all 16 local sessions. AC2: the gap is side requests on Haiku (titles, summaries) and short classifier-style Opus side calls, both now side rows from cost-state, plus interrupted responses that cost-state leaves out (b47eac2a, noted in the report); every other session matches cost-state to the token. Older sessions with over-TTL cache misses were cleaned up from this machine, so miss detection is covered by unit tests only. 94 tests pass, also against the AOT build.
<!-- SECTION:NOTES:END -->
