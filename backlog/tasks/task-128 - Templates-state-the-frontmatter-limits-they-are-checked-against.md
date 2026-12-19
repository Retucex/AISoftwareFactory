---
id: TASK-128
title: Templates state the frontmatter limits they are checked against
status: Done
assignee: []
created_date: '2026-12-17T22:24:53Z'
updated_date: '2026-12-19T17:43:29Z'
labels:
  - docs
dependencies: []
references:
  - knowledge/retros/2026-12-17-notices-session.md
modified_files:
  - templates/idea.md
  - templates/research.md
  - templates/question.md
  - tools/factory/Factory.Tests/DocTemplateTests.cs
priority: medium
ordinal: 146000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Fast lane: the notices idea failed factory index on a description over 120 characters, and the allowed statuses had to be looked up in conventions §4. Retrospective: knowledge/retros/2026-12-17-notices-session.md.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 templates/idea.md, research.md and question.md carry a comment with the description limit and the type's allowed statuses
- [x] #2 the comments match the checks in Registry.cs and conventions §4
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
The three templates carry a comment line above description (one line, at most 120 characters) and above status (the type's statuses). They are whole lines because a trailing comment after an empty description would be read as its value. DocTemplateTests fails when a template or conventions §4 stops matching Registry.cs and DocCheck.MaxDescription. All 588 tests pass.
<!-- SECTION:FINAL_SUMMARY:END -->
