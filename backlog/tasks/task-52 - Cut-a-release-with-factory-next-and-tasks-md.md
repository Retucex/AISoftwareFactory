---
id: TASK-52
title: Cut a release with factory next and tasks-md
status: To Do
assignee: []
created_date: '2026-12-14T19:35:03Z'
labels:
  - build
  - ready-for-human
dependencies: []
priority: medium
ordinal: 60000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Installed releases 0.1.0 and 0.1.1 predate factory next, tasks-md, index's label check and the current workflow.md, so personal-factory's CLAUDE.md points at this checkout's dispatcher. Run the release workflow (dry_run first), install it, bump personal-factory's factory.yml and remove the checkout note from its CLAUDE.md. Publishing needs the owner's go-ahead.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 A release containing next and tasks-md is published and installed
- [ ] #2 personal-factory uses it, with no pointer to the checkout
<!-- AC:END -->
