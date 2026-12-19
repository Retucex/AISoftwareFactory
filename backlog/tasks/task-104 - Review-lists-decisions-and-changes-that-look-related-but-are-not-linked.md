---
id: TASK-104
title: Review lists decisions and changes that look related but are not linked
status: Done
assignee: []
created_date: '2026-12-16T18:57:40Z'
updated_date: '2026-12-19T20:27:08Z'
labels:
  - build
  - cli
  - link-review
dependencies:
  - TASK-98
  - TASK-95
documentation:
  - openspec/changes/archive/2026-12-17-link-review/specs/index/spec.md
priority: low
ordinal: 122000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice 7 of change link-review. Candidate: a decision and a change that do not name each other and whose texts overlap strongly, ranked by score. Start from shared rare terms in titles and bodies plus close creation dates (the proposal's guess), tune on this repo before shipping. Spec: 'Possibly related decisions and changes'.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Scenario has a unit test on fixture texts
- [x] #2 Score tuned on this repo: the top results read by hand and the cut-off recorded in the final summary
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Adds the possibly-related candidate: cosine of TF-IDF vectors (words of 4+ letters, task and decision IDs and common words left out) over every decision (title and body) and change (name and proposal), pairs that name each other on either side skipped. Tuned on this repo (14 decisions, 5 changes): the one real link (decision-14, referenced-stores) scores 0.56; unlinked pairs score 0.13 or less (decision-7 with decision-change-links 0.13, with archived-change-text 0.12, with openspec-checks 0.11; decision-8 with openspec-checks 0.10; decision-2 with referenced-stores 0.10), all same-topic, none a decision the change builds. Cut-off 0.15 (LinkReview.Cutoff). Creation dates were left out: every decision and change here is from the same week, so they carried no signal; revisit with a larger workspace.
<!-- SECTION:FINAL_SUMMARY:END -->
