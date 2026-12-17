---
id: TASK-12
title: 'Onboarding slice: move TeensyPilot from footprint none to full'
status: Done
assignee: []
created_date: '2026-12-11T15:59:13Z'
updated_date: '2026-12-17T19:47:51Z'
labels:
  - build
  - ready-for-human
dependencies:
  - TASK-6
documentation:
  - knowledge/research/onboarding-slice-teensypilot.md
priority: high
ordinal: 12000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
After the brownfield slice, opt TeensyPilot in: move its targets/TeensyPilot/ folders into the repo, move its tasks, set footprint to full (docs/conventions.md §2.3). Then take one more change from idea to merged PR at full, and record what broke in a knowledge doc.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 TeensyPilot's specs, glossary, skills' docs, map and tasks live in the repo (openspec/, GLOSSARY.md, docs/agents/, groma/, backlog/), arriving through a PR
- [x] #2 The workspace keeps no targets/teensypilot/ or teensypilot store; its repo doc says footprint full; factory doctor and factory index --check pass
- [x] #3 One more change goes from idea to merged PR at footprint full
- [x] #4 What broke or was manual is recorded in a knowledge doc, with follow-ups for TASK-81
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-17: move done by hand. TeensyPilot branch factory-full (commit, not pushed) adds openspec/, GLOSSARY.md, docs/agents/, groma/, backlog/ (PF-n -> TASK-n). personal-factory 3cf17a9 drops targets/teensypilot and the store, footprint full; doctor and index --check pass. Findings part 1 in knowledge/research/onboarding-slice-teensypilot.md.

PR #2 (move) merged. Change clamp-stick-pulses: idea in personal-factory, change and slice TASK-13 in the repo, PR #3 open. Found and fixed TASK-114 (tasks-md at full). Follow-ups TASK-115 to 117, comment on TASK-81. Left: merge PR #3, archive the change in the repo, check AC #3.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
TeensyPilot moved from footprint none to full by hand (PR #2: openspec/, GLOSSARY.md, docs/agents/, groma/, backlog/ in the repo; workspace targets/ and store removed). Change clamp-stick-pulses taken from idea to merged PR #3 at full, archive in PR #4. Fixed TASK-114 (tasks-md at full) on the way. Findings 1-12 in knowledge/research/onboarding-slice-teensypilot.md; follow-ups TASK-115 to 117 and a comment on TASK-81.
<!-- SECTION:FINAL_SUMMARY:END -->
