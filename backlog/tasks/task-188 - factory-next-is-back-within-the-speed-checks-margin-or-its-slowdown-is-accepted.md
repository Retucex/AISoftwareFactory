---
id: TASK-188
title: >-
  factory next is back within the speed check's margin, or its slowdown is
  accepted
status: In Progress
assignee: []
created_date: '2026-12-22T20:41:17Z'
updated_date: '2026-12-23T04:59:29Z'
labels:
  - ready-for-agent
  - build
dependencies: []
references:
  - groma:nextcommand
  - groma:board
documentation:
  - docs/benchmarks.md
  - knowledge/research/factory-cli-speed.md
priority: medium
ordinal: 206000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Fast lane: no requirement changes. The speed workflow failed on next in two of its last three finished runs: 16% slower than the reference, where the margin is 15% and 5 ms (runs 50945983552 and 50948979388, medians 53 ms and 44 ms; run 50947817037 between them passed). It follows the slices of next-all-repos, but the cause is not confirmed and noise is possible so close to the margin. The next slice that touches next reads more boards inside a repo, so this is settled first. How to find the cause and what accepting takes: docs/benchmarks.md §5.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 A note on this task names the cause, with the medians that show it
- [ ] #2 The speed workflow passes on next, through a fix or through a new REFERENCE the owner agreed to, with its row in knowledge/research/factory-cli-speed.md
- [ ] #3 factory next prints what it printed before
<!-- AC:END -->
