---
id: TASK-136
title: Retrospective doc type, template and index section
status: To Do
assignee: []
created_date: '2026-12-17T23:42:23Z'
labels:
  - build
  - retrospectives
dependencies: []
references:
  - groma:registry
  - groma:doccheck
  - groma:indexrender
documentation:
  - openspec/changes/retrospectives/specs/retrospectives/spec.md
priority: medium
ordinal: 154000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change retrospectives. The tracer: a retrospective written from the template is valid and listed. Idea: knowledge/ideas/retrospectives.md.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 docs/conventions.md and Registry.cs add type retrospective (folder knowledge/retros/, statuses open and closed, sections scope, Findings, Follow-ups)
- [ ] #2 templates/retrospective.md has the one-line scope, the Findings table (#, step, gap, evidence, workaround) and the Follow-ups list (F<n>: task, decision or no action: <why>)
- [ ] #3 factory index accepts a doc written from the template and lists it under Retrospectives in knowledge/index.md
- [ ] #4 workflow.md §1 says retrospectives instead of findings docs; end-to-end test on a fixture workspace
<!-- AC:END -->
