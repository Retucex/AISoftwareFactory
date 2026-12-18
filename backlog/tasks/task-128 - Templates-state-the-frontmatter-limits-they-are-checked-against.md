---
id: TASK-128
title: Templates state the frontmatter limits they are checked against
status: To Do
assignee: []
created_date: '2026-12-17T22:24:53Z'
updated_date: '2026-12-18T05:02:21Z'
labels:
  - docs
dependencies: []
references:
  - knowledge/retros/2026-12-17-notices-session.md
priority: medium
ordinal: 146000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Fast lane: the notices idea failed factory index on a description over 120 characters, and the allowed statuses had to be looked up in conventions §4. Retrospective: knowledge/retros/2026-12-17-notices-session.md.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 templates/idea.md, research.md and question.md carry a comment with the description limit and the type's allowed statuses
- [ ] #2 the comments match the checks in Registry.cs and conventions §4
<!-- AC:END -->
