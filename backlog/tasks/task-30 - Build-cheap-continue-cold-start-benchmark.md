---
id: TASK-30
title: 'Build: cheap ''continue'' cold-start benchmark'
status: Done
assignee: []
created_date: '2026-12-12T02:14:46Z'
updated_date: '2026-12-14T00:25:50Z'
labels:
  - build
  - benchmark
dependencies: []
references:
  - knowledge/research/benchmarking-token-usage.md
priority: medium
ordinal: 38000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Test the workflow claim that the board carries the state: a fresh session in a repo using the factory, given only the prompt 'continue', should find the right in-progress task and next step. Keep it as cheap and fast as possible; cost matters more than speed.

Design, cheapest first:
- Fixture: a tiny factory workspace pinned to a commit, with one In Progress task holding a known next step, one distractor To Do task, and little else, so orientation reads are small. Fresh copy per run.
- Run: one headless call, prompt exactly 'continue', in plan or read-only mode so it orients and states the next step but writes nothing; a low turn cap; the cheapest model that passes, set in config, not hard-coded.
- Checks, all automatic, no model judge: the output names the right task id and next step, and no files changed. Report cost and tokens from the runner's own JSON output (no dependency on TASK-27), plus turns and files read.
- One trial by default as a smoke test; 3 trials only when comparing two toolkit refs.

Isolate the Claude Code invocation as stack specific. TASK-28 can reuse this runner and fixture.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 One script runs the benchmark in a single command against a toolkit ref
- [x] #2 Pass or fail is automatic: right task and next step named, no files written
- [x] #3 Reports cost, tokens, turns and files read per run
- [x] #4 A smoke run costs under an agreed cap (set when built) and the cap is recorded
- [x] #5 Claude Code invocation and model choice isolated as config
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-12: built in tools/bench/ (docs/benchmarks.md): Node runner continue/run.mjs builds the workspace from the toolkit at --ref plus a fixed fixture (BENCH-2 In Progress with a known next step, BENCH-3 higher-priority distractor), runs one read-only headless session with prompt 'continue', checks task id, next-step patterns, clean git status and cost cap with no judge. Claude Code adapter (adapters/claude-code.mjs) and agent.json (adapter, model, budget) are the only stack-specific parts; user settings, MCP and skills are kept out. 9 unit tests (node --test tools/bench). Measured on 0.1.1: Haiku 1/3 at ~$0.003 (picked the distractor: never ran backlog task list; the workspace CLAUDE.md does not say how to resume), Sonnet 4/4 at ~$0.04. Default Sonnet, cap $0.10 per smoke run proposed; AC 4 waits for the owner to agree the cap.

2026-12-13: cap agreed: Haiku default, $0.01 per smoke run (agent.json, expect.json, docs/benchmarks.md §2.1). After e448bfd (template: run factory next plainly; in progress beats any To Do) Haiku passed 10/10 at $0.0028-0.0034, every run calling factory next.
<!-- SECTION:NOTES:END -->
