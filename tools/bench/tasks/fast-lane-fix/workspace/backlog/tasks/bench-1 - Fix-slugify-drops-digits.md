---
id: BENCH-1
title: 'Fix: slugify drops digits'
status: To Do
assignee: []
created_date: '2026-12-10T09:00:00Z'
labels:
  - widget
  - bug
  - ready-for-agent
dependencies: []
priority: medium
ordinal: 1000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
slugify('Top 10 tips') returns 'top-tips'; it should return 'top-10-tips'. Digits are kept like letters. Code: the widget repo, checked out at ../product (next to this workspace).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Digits are kept in slugs
- [ ] #2 A test covers it
<!-- AC:END -->
