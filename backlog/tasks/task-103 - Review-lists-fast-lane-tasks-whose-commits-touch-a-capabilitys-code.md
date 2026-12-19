---
id: TASK-103
title: Review lists fast-lane tasks whose commits touch a capability's code
status: Done
assignee: []
created_date: '2026-12-16T18:57:40Z'
updated_date: '2026-12-19T20:27:07Z'
labels:
  - build
  - cli
  - link-review
dependencies:
  - TASK-98
references:
  - groma:linkreview
documentation:
  - openspec/changes/archive/2026-12-17-link-review/specs/index/spec.md
priority: low
ordinal: 121000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice 6 of change link-review. First decide, with the owner, how a capability names its code (a path list in each living spec's Purpose, a map in factory.yml, or groma elements; see the proposal's guess) and record it in conventions. Then the candidate: a Done task with no change label whose TASK-<n> commits touch a capability's code. Spec: 'Possible requirement changes without a change'.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 How a capability names its code is decided and written in conventions.md
- [x] #2 Scenario has a test on a fixture git repo
- [x] #3 Run on this repo: top results read by hand, false positives noted in the final summary
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Candidate 6, fast-lane-code-change. Decided with the owner: a living spec names its code as groma elements on a Code: line of its Purpose (conventions §5.1); this repo's 11 specs now have one. Review reads Purpose through openspec show, element files (and children) through groma view, commits through git log --name-only, and counts a commit for a spec only after the spec file was added. Tests: pure-function cases plus a fixture git repo (LinkReviewFastLaneTests). Run on this repo: without the after-the-spec rule it listed 28 tasks, all false positives (TASK-8 to TASK-84: commits from before the specs were backfilled in 2b3116a on 2026-12-16, so no requirement existed to change); with it, none, which is right (every task that touched CLI code since then carries its change label). Cost: review went from 2.7 s to 3.9 s on this repo, the groma calls run in parallel. Not covered: repos at footprint full (their specs are not in the workspace) and target repos with no recorded checkout.
<!-- SECTION:FINAL_SUMMARY:END -->
