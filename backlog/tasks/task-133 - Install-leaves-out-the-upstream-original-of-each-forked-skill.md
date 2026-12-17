---
id: TASK-133
title: Install leaves out the upstream original of each forked skill
status: To Do
assignee: []
created_date: '2026-12-17T22:29:28Z'
updated_date: '2026-12-17T23:49:53Z'
labels:
  - build
dependencies: []
references:
  - knowledge/ideas/factory-skills.md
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
- [ ] #4 grill-with-docs, to-tickets and domain-modeling are left out; grilling stays installed
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Amended 2026-12-17: the forked upstream originals are grill-with-docs, to-tickets and domain-modeling; grilling stays installed, since factory-grill calls it.

Same intent as TASK-135: goes in the factory-skills change (knowledge/ideas/factory-skills.md).
<!-- SECTION:NOTES:END -->
