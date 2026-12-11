---
id: TASK-9
title: Lock npm transitive dependencies per release
status: To Do
assignee: []
created_date: '2026-12-11T02:07:27Z'
labels:
  - build
dependencies: []
priority: low
ordinal: 9000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
factory install pins each npm package exactly, but not their dependencies. Ship an npm lockfile per toolkit release so installs are reproducible (distribution.md §2 guess).
<!-- SECTION:DESCRIPTION:END -->
