---
id: TASK-1
title: 'Index script: rebuild knowledge/index.md and validate frontmatter'
status: To Do
assignee: []
created_date: '2026-12-11T01:36:31Z'
labels:
  - build
  - ready-for-agent
dependencies: []
documentation:
  - docs/conventions.md
priority: high
ordinal: 1000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Script in tools/ that rebuilds knowledge/index.md from frontmatter and validates every OKF doc against the key registry in docs/conventions.md §4.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Rebuilds knowledge/index.md deterministically
- [ ] #2 Fails on unknown keys, missing type/description, or invalid status per type
<!-- AC:END -->
