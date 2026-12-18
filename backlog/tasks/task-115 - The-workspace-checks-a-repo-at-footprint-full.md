---
id: TASK-115
title: The workspace checks a repo at footprint full
status: To Do
assignee: []
created_date: '2026-12-17T19:44:41Z'
updated_date: '2026-12-18T04:40:20Z'
labels:
  - build
  - cli
dependencies: []
documentation:
  - knowledge/research/onboarding-slice-teensypilot.md
ordinal: 133000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
At full, factory index cannot run in the repo (no factory.yml) and, run in the workspace, checks nothing in the repo: its board, its changes, or a workspace idea's change: link into it (onboarding findings 6, 10, 11). Changes index's behaviour, so it needs an OpenSpec change.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 factory index in the workspace checks the board and changes of a repo at full whose checkout it can find
- [ ] #2 A workspace idea whose change: names a change in that repo is checked, and a wrong name is reported
- [ ] #3 When the checkout can't be found, index says it skipped the repo
- [ ] #4 The full tracker doc's factory index instruction works where it says to run it
- [ ] #5 End-to-end tests cover a good link, a broken link and a missing checkout
<!-- AC:END -->
