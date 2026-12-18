---
id: TASK-116
title: domain.md at full sends decisions to the repo's Backlog.md board
status: To Do
assignee: []
created_date: '2026-12-17T19:44:41Z'
updated_date: '2026-12-18T04:40:20Z'
labels:
  - build
  - docs
dependencies: []
documentation:
  - knowledge/research/onboarding-slice-teensypilot.md
ordinal: 134000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
templates/agents/domain-repo.md says decisions live in docs/adr/; at full they are Backlog.md decisions on the repo's board (onboarding finding 4). With footprint specs, they stay in the workspace, so the template may need a full and a specs variant.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 At full, the rendered domain.md names `backlog decision list --plain` for reading decisions and sends new ones to the repo's board
- [ ] #2 At full, the rendered domain.md doesn't mention docs/adr/
- [ ] #3 At specs, the rendered domain.md sends new decisions to the workspace's board
- [ ] #4 Register end-to-end tests check both footprints
<!-- AC:END -->
