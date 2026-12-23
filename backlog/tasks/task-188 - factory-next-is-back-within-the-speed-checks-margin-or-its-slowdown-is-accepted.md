---
id: TASK-188
title: >-
  factory next is back within the speed check's margin, or its slowdown is
  accepted
status: Done
assignee: []
created_date: '2026-12-22T20:41:17Z'
updated_date: '2026-12-23T05:25:07Z'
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
modified_files:
  - tools/factory/Factory.Cli/Backlog/Board.cs
  - tools/factory/Factory.Cli/Commands/NextCommand.cs
  - tools/factory/Factory.Cli/Okf/ResearchStatus.cs
  - tools/factory/Factory.Tests/NextTests.cs
priority: medium
ordinal: 206000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Fast lane: no requirement changes. The speed workflow failed on next in two of its last three finished runs: 16% slower than the reference, where the margin is 15% and 5 ms (runs 50945983552 and 50948979388, medians 53 ms and 44 ms; run 50947817037 between them passed). It follows the slices of next-all-repos, but the cause is not confirmed and noise is possible so close to the margin. The next slice that touches next reads more boards inside a repo, so this is settled first. How to find the cause and what accepting takes: docs/benchmarks.md §5.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A note on this task names the cause, with the medians that show it
- [x] #2 The speed workflow passes on next, through a fix or through a new REFERENCE the owner agreed to, with its row in knowledge/research/factory-cli-speed.md
- [x] #3 factory next prints what it printed before
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-23: the slowdown is real and comes from slice TASK-174 of next-all-repos: since then next asks for the open dependencies of every task, not only of the open ones, and each call built a dictionary of the whole board, so 0.9 MB more is allocated (23.3 to 24.2 MB) with the same files read. That is about 1 ms of CPU time (medians of 60 runs taken in turn on the fixture: bbacd33 21.9 ms, 6f21cdb 22.0, a4af3a3 22.7, c4bc1e3 to 8f5e2b7 about 23). In CI the two failures are the only two runs on a Xeon 8370C (+7 and +6 ms, with the fastest run the same as the reference); why it costs more there is not confirmed, more time in garbage collection is likely.

Fix: the dictionary is built once per board; the research count takes the board next already read, instead of reading every task file twice more; only the frontmatter of a task file is split into lines. Now 9.9 MB allocated, 693 read calls instead of 1728, and no garbage collection where there was one. Medians of 80 runs in turn, CPU time: bbacd33 21.9 ms, before 23.4 ms, after 13.4 ms; the speed check on next: 21 ms reference, 12 ms now (-41%). Same output as before in this workspace, personal-factory and the bench fixture, with and without --label and --limit. REFERENCE is not moved. Next: criterion 2, the speed workflow on GitHub after the push.

Speed run 51255137138 passed: next 48 ms at the reference, 29 ms here (-40%), every other command within 4%. REFERENCE moved to this fix (benchmarks.md §5: a clear gain needs no owner's word), with its row in factory-cli-speed.md.
<!-- SECTION:NOTES:END -->
