---
id: TASK-161
title: The factory CLI's speed is benchmarked and its slowest commands are faster
status: To Do
assignee: []
created_date: '2026-12-19T18:11:49Z'
updated_date: '2026-12-19T18:15:09Z'
labels:
  - ready-for-agent
dependencies: []
references:
  - docs/benchmarks.md
  - groma:indexcommand
  - groma:linkscommand
  - groma:viewcommand
  - groma:viewapp
  - groma:viewmodel
  - groma:boardwatch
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
- [ ] #1 One command times the factory commands that read the workspace (at least index, index --review, links, next, notices and the session-start hook) on a fixed fixture, with several runs each, and reports the median and spread; it runs no agent and costs nothing
- [ ] #2 A baseline is recorded in a knowledge/ doc with the machine, the toolkit version and where the time goes in the slowest commands
- [ ] #3 A target time per command is agreed with the owner, and each command meets it or the doc says why it cannot
- [ ] #4 Each improvement is recorded with its before and after times, and command output is unchanged
- [ ] #5 docs/benchmarks.md says how to run it and compare two versions
- [ ] #6 factory view is profiled and benchmarked too, on the same fixture and without a person at the keyboard: time to the first usable screen, to open an item and its links, to move through the list, and to reload after a workspace file changes; its baseline, targets and improvements are recorded like the other commands'
<!-- AC:END -->
