---
id: TASK-185
title: The board watcher test passes on Windows every time
status: In Progress
assignee:
  - '@claude'
created_date: '2026-12-21T21:22:42Z'
updated_date: '2026-12-22T01:53:28Z'
labels:
  - build
dependencies: []
references:
  - groma:factory
modified_files:
  - tools/factory/Factory.Cli/Work/BoardWatch.cs
  - tools/factory/Factory.Tests/BoardWatchTests.cs
priority: low
ordinal: 203000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Fast lane: a test fix, no requirement changes. BoardWatchTests.A_burst_of_writes_gives_one_call_and_scratch_files_give_none sometimes sees 2 reloads where it expects 1 on the Windows runner (ci-other-os runs 50716247749 and 50901592632, attempt 1), and passes on rerun. ci-other-os then fails for a change that did not touch the watcher. Windows' file watcher can deliver a burst's events late, after the debounce window has closed.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 The test passes in 20 consecutive Windows runs of ci-other-os, or reruns of its job, without changing what view's reload promises
<!-- AC:END -->
