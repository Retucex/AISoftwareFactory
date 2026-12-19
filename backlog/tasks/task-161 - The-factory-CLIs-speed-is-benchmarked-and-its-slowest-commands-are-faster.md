---
id: TASK-161
title: The factory CLI's speed is benchmarked and its slowest commands are faster
status: Done
assignee: []
created_date: '2026-12-19T18:11:49Z'
updated_date: '2026-12-19T19:38:00Z'
labels:
  - ready-for-agent
dependencies: []
references:
  - knowledge/research/factory-cli-speed.md
  - docs/benchmarks.md
  - groma:indexcommand
  - groma:linkscommand
  - groma:viewcommand
  - groma:viewapp
  - groma:viewmodel
  - groma:boardwatch
  - groma:toolreads
  - groma:mapelements
modified_files:
  - docs/benchmarks.md
  - knowledge/research/factory-cli-speed.md
  - tools/bench/bench.test.mjs
  - tools/bench/speed/run.mjs
  - tools/bench/speed/terminal.mjs
  - tools/factory/Factory.Cli/Backlog/DecisionLinks.cs
  - tools/factory/Factory.Cli/Backlog/FastLaneReview.cs
  - tools/factory/Factory.Cli/Backlog/LinkCheck.cs
  - tools/factory/Factory.Cli/Backlog/LinkReview.cs
  - tools/factory/Factory.Cli/Backlog/SpecCode.cs
  - tools/factory/Factory.Cli/Commands/IndexCommand.cs
  - tools/factory/Factory.Cli/Machine.cs
  - tools/factory/Factory.Cli/ToolReads.cs
  - tools/factory/Factory.Cli/Work/MapElements.cs
  - tools/factory/Factory.Cli/Work/WorkGraph.cs
  - tools/factory/Factory.Cli/Work/WorkLoader.cs
  - tools/factory/Factory.Tests/ToolReadsTests.cs
  - docs/conventions.md
ordinal: 179000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Nothing times the factory CLI, so it gets slower without anyone noticing: TASK-129 took `factory index --check` on this repo from about 4 s to 6 s, seen only because someone happened to time it. Agents run these commands many times a session and wait on each. Single runs on 2026-12-19 (Linux x64, native build, 176 tasks, 21 changes, 15 specs): `index --check` 5.6 s, `links TASK-129` 2.9 s, `notices` 0.02 s. Every `openspec` call starts Node (about 0.3 s each), which is a likely main cost but has not been profiled. Reads must stay within docs/conventions.md §5.2: no reading another tool's files for speed without a listed exception.

tools/bench already measures agent sessions (cost, tokens, turns) and is separate from this.

> [!question] Guess
> I read "benchmark the factory itself" as the speed of its commands, not the token cost of sessions that use it. Confirm with the owner if the work starts to drift towards the second.

Iterate: measure, fix the largest cost, measure again. An improvement that changes what a command requires or prints needs an OpenSpec change of its own (CLAUDE.md rule 9).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 One command times the factory commands that read the workspace (at least index, index --review, links, next, notices and the session-start hook) on a fixed fixture, with several runs each, and reports the median and spread; it runs no agent and costs nothing
- [x] #2 A baseline is recorded in a knowledge/ doc with the machine, the toolkit version and where the time goes in the slowest commands
- [x] #3 A target time per command is agreed with the owner, and each command meets it or the doc says why it cannot
- [x] #4 Each improvement is recorded with its before and after times, and command output is unchanged
- [x] #5 docs/benchmarks.md says how to run it and compare two versions
- [x] #6 factory view is profiled and benchmarked too, on the same fixture and without a person at the keyboard: time to the first usable screen, to open an item and its links, to move through the list, and to reload after a workspace file changes; its baseline, targets and improvements are recorded like the other commands'
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-19: bench in tools/bench/speed, baseline and improvements in knowledge/research/factory-cli-speed.md. index 6.96 s to 2.98 s, index --review 11.18 s to 4.40 s, links 3.42 s to 1.63 s, view first screen 3.29 s to 1.10 s, reload 3.77 s to 1.89 s; output unchanged. Next: the owner agrees the targets (AC 3, which AC 6 also needs) and decides whether links and index may read decision files directly (a row in conventions 5.2), which would bring links to about 0.3 s and index to about 1.1 s.

2026-12-19, later: the owner agreed the targets and that decision files are read directly (conventions 5.2). Done: links 5.52 s to 0.56 s, index 9.50 s to 1.83 s, view reload 5.80 s to 0.82 s, all on battery, where everything is about 1.6 times slower. Next: run node tools/bench/speed/run.mjs once on mains power, record it in the Targets table of knowledge/research/factory-cli-speed.md, then check AC 3 and 6 and close.

2026-12-19: measured on mains power at 821a074: every target met, by the slowest run too (index 1.06 s, index --review 2.06 s, links 0.32 s, view first screen 0.27 s, reload 0.66 s). Closed.

2026-12-19, after closing: the owner asked for lower targets, to keep a close eye on performance. tools/bench/speed now holds them (about a quarter above the measured medians), marks a miss and exits 1; it rests between heavy runs so the processor's burst speed does not skew them. Two full runs met all.
<!-- SECTION:NOTES:END -->
