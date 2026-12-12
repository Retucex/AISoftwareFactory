---
id: TASK-30
title: 'Build: cheap ''continue'' cold-start benchmark'
status: To Do
assignee: []
created_date: '2026-12-12T02:14:46Z'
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
- [ ] #1 One script runs the benchmark in a single command against a toolkit ref
- [ ] #2 Pass or fail is automatic: right task and next step named, no files written
- [ ] #3 Reports cost, tokens, turns and files read per run
- [ ] #4 A smoke run costs under an agreed cap (set when built) and the cap is recorded
- [ ] #5 Claude Code invocation and model choice isolated as config
<!-- AC:END -->
