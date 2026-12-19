---
id: TASK-131
title: Spec the session-start hook and the guard
status: Done
assignee: []
created_date: '2026-12-17T22:24:54Z'
updated_date: '2026-12-19T20:22:24Z'
labels:
  - build
  - hook-spec
dependencies: []
references:
  - groma:hookcommand
  - knowledge/retros/2026-12-17-notices-session.md
documentation:
  - openspec/changes/archive/2026-12-19-hook-spec/specs/hook/spec.md
priority: medium
ordinal: 149000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
No spec covers factory hook session-start or guard; their behaviour is in decision-5, decision-9 and docs/distribution.md §5. The notices change had to put its hook requirement in the notices spec. A change backfilling a hook spec from today's behaviour, with no behaviour change. Retrospective: knowledge/retros/2026-12-17-notices-session.md.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 a hook capability spec describes today's session-start and guard behaviour, with scenarios
- [x] #2 the notices hook requirement moves there if notices is still active
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Change hook-spec adds the hook capability from today's code; no behaviour change. AC 2: the notices change was already archived, so its hook requirement stays in the notices spec and the hook spec's Purpose points to it.
<!-- SECTION:NOTES:END -->
