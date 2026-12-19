---
id: TASK-95
title: Index checks that a decision and its change name each other
status: Done
assignee: []
created_date: '2026-12-16T18:57:21Z'
updated_date: '2026-12-19T20:27:03Z'
labels:
  - build
  - cli
  - decision-change-links
dependencies: []
documentation:
  - >-
    openspec/changes/archive/2026-12-16-decision-change-links/specs/index/spec.md
priority: medium
ordinal: 113000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice 1 of change decision-change-links. Read the Decisions: line that opens each proposal's What Changes (active and archived changes, every store index reads); warn when a listed decision's Related list lacks change:<name>, when a decision's Related list names change:<name> but the proposal's line does not name it, and when the line names a decision that does not exist. Warnings, failures under --check. Mentions elsewhere in a proposal and proposals with no line are not reported. Reuse the Related list reader factory links has. Specs: requirements 'Decisions line read' and 'Decisions and changes name each other'.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Each scenario of both requirements has a unit test on the pure check
- [x] #2 End-to-end factory index test on a fixture with a one-sided link fails under --check
- [x] #3 conventions.md §5.1 defines the Decisions: line; workflow.md §2 step 3 says promotion writes it; user-guide.md lists the check
- [x] #4 This repo's proposals get their Decisions: line (referenced-stores: decision-14; decision-change-links and link-review: none) and factory index --check passes
<!-- AC:END -->
