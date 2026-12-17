---
id: TASK-133
title: Install leaves out the upstream original of each forked skill
status: To Do
assignee: []
created_date: '2026-12-17T22:29:28Z'
labels:
  - build
dependencies: []
documentation:
  - docs/distribution.md
priority: medium
ordinal: 151000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
decision-17 point 3: two skills must never compete for one request. The installer and adapters need a list of forked upstream skills and must not install those. Changes install's behaviour, so it needs an OpenSpec change before it is built (CLAUDE.md rule 9).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 an OpenSpec change is promoted and this task carries its label before it is built
- [ ] #2 a forked upstream skill is pinned but not installed for agents; the factory fork is installed instead
- [ ] #3 factory doctor reports an upstream original of a forked skill found installed
<!-- AC:END -->
