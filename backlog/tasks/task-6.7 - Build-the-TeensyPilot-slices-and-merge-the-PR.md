---
id: TASK-6.7
title: Build the TeensyPilot slices and merge the PR
status: In Progress
assignee: []
created_date: '2026-12-11T16:03:09Z'
updated_date: '2026-12-14T03:30:45Z'
labels:
  - build
  - ready-for-human
dependencies:
  - TASK-6.6
  - TASK-8
  - TASK-13
  - TASK-14
  - TASK-15
  - TASK-16
  - TASK-17
  - TASK-19
  - TASK-20
  - TASK-21
  - TASK-22
  - TASK-23
  - TASK-44
parent_task_id: TASK-6
ordinal: 19000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Build the slices from the frontier on a branch of TeensyPilot, review them, open one PR, and merge it once the owner approves. Opening and merging the PR need the owner's go-ahead.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 PR merged on github.com/Retucex/TeensyPilot
- [ ] #2 TeensyPilot has no factory files committed
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-11: workspace TASK-1 to 3 built with /implement in a session started in the workspace with --add-dir; TeensyPilot 2.0 commits 04a579f, 3f27e6f, 8b2a61b, all local, none pushed, no factory files tracked. Paused here on purpose: fix the batch from the 6.8 findings first, then build the rest of the frontier (workspace TASK-4 next), open the PR and merge with the owner's go-ahead.

2026-12-11: the fix batch is now this task's dependencies. Start build sessions as: cd ~/source/repos/personal-factory && claude --add-dir ~/source/repos/TeensyPilot (TASK-13 may change this).

2026-12-11: workspace tasks renumbered TASK-n -> PF-n (TASK-19); the workspace TASK-1 to 4 above are now PF-1 to 4.

2026-12-13: TASK-23 done. personal-factory's CLAUDE.md and targets/teensypilot/agents/issue-tracker.md predate it: copy rules 7-8 and the tracker doc's slicing and deferred-findings sections in by hand.

2026-12-13: TASK-44 done: factory tasks-md <change> generates tasks.md. Copy the tracker doc's new publish and close lines into personal-factory's targets/teensypilot/agents/issue-tracker.md too; the first run replaces TeensyPilot's hand-written tasks.md.

2026-12-13: TASK-22 done: scanners pinned in factory.lock.yml. For TeensyPilot: groma plugin add @groma/scanner-csharp@0.2.3 (and @groma/scanner-cpp@0.1.1, experimental), then groma scan; the .ino sketches stay unmapped.

2026-12-13: TASK-14 done: factory index checks change-name labels against OpenSpec. In personal-factory, list the board's own labels in backlog/config.yml labels: or index will warn about them.

2026-12-13: TASK-17 done (decision-9). personal-factory's CLAUDE.md predates it: copy the domain-modeling sentence from the template's rule 1. Nothing blocks this task now; the session needs the owner (ready-for-human).

2026-12-13: the workspace template now says closing a done, checked task is part of the task (rules 4 and 9, 6b8d320; benchmarks.md §4.5). Copy that into personal-factory's CLAUDE.md too.

2026-12-13: workspace template rule 10 (index first, then bodies; a48c6cc) is new too; copy it into personal-factory's CLAUDE.md with the closing rule.
<!-- SECTION:NOTES:END -->
