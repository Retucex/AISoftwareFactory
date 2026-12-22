---
id: TASK-172
title: >-
  Review no longer lists decisions and changes only because their texts are
  alike
status: Done
assignee:
  - '@claude'
created_date: '2026-12-21T18:32:50Z'
updated_date: '2026-12-22T01:53:46Z'
labels:
  - ready-for-agent
  - drop-related-pairs
  - cli
dependencies: []
references:
  - groma:linkreview
documentation:
  - knowledge/research/role-of-decisions.md
  - openspec/changes/archive/2026-12-21-drop-related-pairs/specs/index/spec.md
modified_files:
  - tools/factory/Factory.Cli/Backlog/LinkReview.cs
  - tools/factory/Factory.Cli/Backlog/DecisionLinks.cs
  - tools/factory/Factory.Cli/Work/WorkGraph.cs
  - tools/factory/Factory.Cli/Work/WorkLoader.cs
  - tools/factory/Factory.Tests/LinkReviewTests.cs
  - docs/user-guide.md
  - docs/conventions.md
priority: low
ordinal: 190000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
The only slice of drop-related-pairs. `factory index --review` pairs decisions and changes with similar texts, and a reader checks each pair at every review. On 2026-12-21 that was 7 of 18 candidates, and in all 7 the proposal's `Decisions:` line had already left the decision out. The line stays required: it is what makes this check redundant.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 factory index --review, in text and with --json, lists no possibly-related candidate; an end-to-end test covers a decision and a change with similar texts and no link
- [x] #2 Review still lists a proposal with no Decisions: line and an accepted decision no change builds, and their tests pass
- [x] #3 The scoring code used only by this check, and its tests, are gone
- [x] #4 docs/user-guide.md no longer lists the pairs among the review candidates
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Review lists no pairs. The new end-to-end test fails on release 0.7.0, which lists the pair, and passes here. WorkGraph.DecisionText and ChangeLine.Text, used only by the scoring, went too.
<!-- SECTION:NOTES:END -->
