---
id: TASK-28
title: 'Build: repeatable factory benchmark across toolkit versions'
status: To Do
assignee: []
created_date: '2026-12-12T02:02:07Z'
updated_date: '2026-12-12T02:18:01Z'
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
- [ ] #1 Reference tasks with automatic checks exist
- [ ] #2 Runner compares two toolkit refs and reports cost and pass^k
- [ ] #3 Runner kept stack agnostic, with the Claude Code invocation isolated
- [ ] #4 The benchmark measures whether agents follow the index-and-frontmatter-first rule (for example full-file reads versus frontmatter or index reads per task) and what that saves
<!-- AC:END -->
