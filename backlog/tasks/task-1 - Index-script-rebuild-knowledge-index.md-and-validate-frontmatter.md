---
id: TASK-1
title: 'Index script: rebuild knowledge/index.md and validate frontmatter'
status: Done
assignee: []
created_date: '2026-12-11T01:36:31Z'
updated_date: '2026-12-11T02:25:30Z'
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
- [x] #1 Rebuilds knowledge/index.md deterministically
- [x] #2 Fails on unknown keys, missing type/description, or invalid status per type
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Built as `factory index [--check]` (tools/factory/factory + index.awk, POSIX awk). Also checks keys per type, enum values, kebab-case names and type folders; writes nothing unless every doc passes. Offline test: sh tools/factory/test-index.sh (31 checks). Fixed two over-long descriptions it found.
<!-- SECTION:NOTES:END -->
