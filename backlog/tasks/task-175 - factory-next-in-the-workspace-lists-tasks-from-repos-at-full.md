---
id: TASK-175
title: factory next in the workspace lists tasks from repos at full
status: To Do
assignee: []
created_date: '2026-12-21T19:59:16Z'
labels:
  - ready-for-agent
  - build
  - next-all-repos
dependencies:
  - TASK-174
references:
  - groma:nextcommand
  - groma:board
  - groma:repos
  - groma:machine
documentation:
  - openspec/changes/next-all-repos/specs/next/spec.md
  - openspec/changes/next-all-repos/proposal.md
priority: medium
ordinal: 193000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change next-all-repos. A repo at footprint full keeps its board in the repo, so the workspace's factory next never mentions its tasks, and new products are created at full. Someone with several repos has to run it in each one. This slice gives one list over the workspace's board and those boards, read from the checkouts recorded on this machine. Task IDs can be the same on two boards, so a dependency is looked up on the task's own board.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 End-to-end tests on a workspace with a real git checkout at full cover each scenario of these requirements in the delta spec: In-progress work first, Filters, Registered repos covered, Ready counts per repo, Folder of each board, Skipped repos named
- [ ] #2 In a workspace with no repo at full, next prints what it printed before
- [ ] #3 docs/conventions.md §5.2 names the boards of repos at full among the files factory next reads
- [ ] #4 docs/user-guide.md describes the shared list, the per-repo ready counts, the skipped repos and --label <repo>
<!-- AC:END -->
