---
id: TASK-162
title: CI fails when a change makes the factory's reading commands clearly slower
status: Done
assignee: []
created_date: '2026-12-19T19:40:35Z'
updated_date: '2026-12-19T20:16:06Z'
labels:
  - ready-for-agent
  - benchmark
dependencies:
  - TASK-161
references:
  - docs/benchmarks.md
  - knowledge/research/factory-cli-speed.md
  - .github/workflows/ci.yml
  - groma:speed-run
  - groma:terminal
modified_files:
  - .github/workflows/speed.yml
  - tools/bench/speed/run.mjs
  - tools/bench/bench.test.mjs
  - docs/benchmarks.md
  - docs/distribution.md
  - knowledge/research/factory-cli-speed.md
priority: medium
ordinal: 180000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Fast lane: CI and the bench only, no toolkit requirement changes. The speed bench (tools/bench/speed, TASK-161) fails a run that misses a target, but nobody runs it on a push, so a slowdown still goes unseen until someone times the CLI by hand. That is how TASK-129 took factory index from about 4 s to 6 s.

The targets cannot be used in CI: they are for one laptop, and hosted machines differ from run to run. Timing two versions in turn on the same machine does compare (--ref and --bin do this), so CI should compare the pushed commit with a reference version and fail on a relative slowdown.

Known so far:
- Release 0.5.0 is a poor reference: it predates TASK-161 and is 3 to 10 times slower on the heavy commands, so it would hide almost any slowdown. Until a newer release exists, use a fixed later commit (3b615e2 or after).
- Comparing only with the previous commit misses a slow drift of small steps.
- The bench needs this repo's full history (its fixture is a pinned commit; the ci workflow checks out shallow) and the pinned tools installed.
- The default run takes about a minute per version, plus a native build of the reference (cached by commit in the temp folder).
- The smallest commands take 8 to 25 ms, where a few ms of noise is a large share.

> [!question] Guess
> Linux x64 only, and a failing check rather than a warning. A slowdown accepted on purpose needs a documented way through.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The check fails when a command or view step is slower than the reference by more than a set margin, and names it; a trial with a deliberate slowdown shows the failure
- [x] #2 The margin is based on at least 5 CI runs of the same version against itself, none of which fails, and the measured spread is recorded in knowledge/research/factory-cli-speed.md
- [x] #3 The reference version is written in one place, with a rule for when it moves, so that small slowdowns cannot add up unseen
- [x] #4 Unit tests in tools/bench cover the comparison, including a slowdown inside and outside the margin
- [x] #5 docs/benchmarks.md §5 and the workflow table in docs/distribution.md describe the check, what to do when it fails and how to accept a slowdown on purpose
- [x] #6 In the background of a push that changes the CLI or the speed bench (nobody waits; a newer such push cancels it), CI times the pushed commit against a reference version on one machine, and the report shows both medians for each command and factory view step
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
tools/bench/speed/run.mjs --check times a fixed REFERENCE (bbacd33) and the version under test in turn, and fails over a margin of 15% and 5 ms. The speed workflow runs it in the background of each push that changes the CLI; nobody waits for it, and agents look at the last result when they start a task. Margin from six CI self-comparisons (largest difference 8% over 50 ms, 3 ms under); a deliberate slowdown failed and was named. Also fixed: the bench's fixture leaked later tasks from main.
<!-- SECTION:FINAL_SUMMARY:END -->
