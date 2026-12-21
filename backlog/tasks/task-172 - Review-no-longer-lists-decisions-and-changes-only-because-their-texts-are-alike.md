---
id: TASK-172
title: >-
  Review no longer lists decisions and changes only because their texts are
  alike
status: To Do
assignee: []
created_date: '2026-12-21T18:32:50Z'
labels:
  - ready-for-agent
  - drop-related-pairs
  - cli
dependencies: []
references:
  - groma:linkreview
documentation:
  - openspec/changes/drop-related-pairs/specs/index/spec.md
  - knowledge/research/role-of-decisions.md
priority: low
ordinal: 190000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
The only slice of drop-related-pairs. `factory index --review` pairs decisions and changes with similar texts, and a reader checks each pair at every review. On 2026-12-21 that was 7 of 18 candidates, and in all 7 the proposal's `Decisions:` line had already left the decision out. The line stays required: it is what makes this check redundant.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 factory index --review, in text and with --json, lists no possibly-related candidate; an end-to-end test covers a decision and a change with similar texts and no link
- [ ] #2 Review still lists a proposal with no Decisions: line and an accepted decision no change builds, and their tests pass
- [ ] #3 The scoring code used only by this check, and its tests, are gone
- [ ] #4 docs/user-guide.md no longer lists the pairs among the review candidates
<!-- AC:END -->
