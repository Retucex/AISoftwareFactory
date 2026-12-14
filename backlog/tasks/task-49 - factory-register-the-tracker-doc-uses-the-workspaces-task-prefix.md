---
id: TASK-49
title: 'factory register: the tracker doc uses the workspace''s task prefix'
status: To Do
assignee: []
created_date: '2026-12-14T19:35:01Z'
labels:
  - build
dependencies: []
priority: medium
ordinal: 57000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
factory init gives a workspace a task prefix (personal-factory -> pf), but register's tracker doc (templates/agents/issue-tracker-backlog.md) always says TASK-<n> and accepts TASK-7. Read the prefix from backlog/config.yml (task_prefix) when filling the template. Found finishing TASK-6.7 (knowledge/research/brownfield-slice-teensypilot.md, finding 9).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 register fills the tracker doc's ID examples with the workspace's prefix
- [ ] #2 A test covers a workspace with a non-default prefix
<!-- AC:END -->
