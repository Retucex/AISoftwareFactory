---
id: TASK-131
title: Spec the session-start hook and the guard
status: To Do
assignee: []
created_date: '2026-12-17T22:24:54Z'
labels:
  - build
dependencies: []
references:
  - knowledge/research/notices-session-retrospective.md
  - groma:hookcommand
priority: medium
ordinal: 149000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
No spec covers factory hook session-start or guard; their behaviour is in decision-5, decision-9 and docs/distribution.md §5. The notices change had to put its hook requirement in the notices spec. A change backfilling a hook spec from today's behaviour, with no behaviour change. Retrospective: knowledge/research/notices-session-retrospective.md.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 a hook capability spec describes today's session-start and guard behaviour, with scenarios
- [ ] #2 the notices hook requirement moves there if notices is still active
<!-- AC:END -->
