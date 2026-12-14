---
id: TASK-28
title: 'Build: repeatable factory benchmark across toolkit versions'
status: Done
assignee: []
created_date: '2026-12-12T02:02:07Z'
updated_date: '2026-12-14T01:46:55Z'
labels:
  - build
  - benchmark
dependencies:
  - TASK-27
  - TASK-30
documentation:
  - knowledge/research/benchmarking-token-usage.md
priority: medium
ordinal: 36000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
A few reference tasks on a fixture repo pinned to a commit (a fast-lane fix, one vertical slice, one research task), each with automatic checks and a short rubric; a headless runner (claude -p --output-format json, fresh clone, same model and effort) doing 3 to 5 trials per task per toolkit git ref; a comparison of median and spread of cost-weighted tokens next to pass^k. Use claude plugin eval for skill-level checks instead of building them. See knowledge/research/benchmarking-token-usage.md.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Reference tasks with automatic checks exist
- [x] #2 Runner compares two toolkit refs and reports cost and pass^k
- [x] #3 Runner kept stack agnostic, with the Claude Code invocation isolated
- [x] #4 The benchmark measures whether agents follow the index-and-frontmatter-first rule (for example full-file reads versus frontmatter or index reads per task) and what that saves
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
tools/bench/compare.mjs runs reference tasks (tools/bench/tasks: fast-lane-fix, vertical-slice, research) on fresh runs built from each toolkit ref (its templates, CLI and own factory register of a small product repo at footprint none, with machine registries kept throwaway), 3 trials by default, against one or two refs. Checks are declarative in task.json (commands incl. hidden tests copied in after the session, task status, which files changed, new files, answer patterns; info checks don't gate), each task has a reference solution (--solution, and a unit test proving solutions pass and untouched runs fail). Reports pass^k (C(c,k)/C(n,k)), median and min-max of cost-weighted tokens (weights in agent.json), and a reading profile: whole-file vs partial vs index reads and the avoidable tokens of frontmatter docs read whole (AC 4). With two refs, a verdict per task: cheaper only if pass^k holds. Shared code in lib.mjs (continue bench now uses it). The Claude Code adapter gained a write mode: any Bash inside Claude Code's sandbox (writes only to the run's folders, no network, fail if unavailable), Edit/Write scoped to the run's folders; probe sessions confirmed outside writes and network are blocked. Smoke run (Haiku, 1 trial each, ~$0.03): research and vertical-slice pass, fast-lane-fix left BENCH-1 open in all three smoke runs (marked as a Guess in benchmarks.md §4.4). No two-ref comparison has been run yet (18 sessions, ~$0.15): needs the owner's go-ahead. Docs: benchmarks.md §3-4, CLAUDE.md.
<!-- SECTION:FINAL_SUMMARY:END -->
