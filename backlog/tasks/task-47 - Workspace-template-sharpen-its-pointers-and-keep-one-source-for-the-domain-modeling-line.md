---
id: TASK-47
title: >-
  Workspace template: sharpen its pointers and keep one source for the
  domain-modeling line
status: To Do
assignee: []
created_date: '2026-12-14T03:30:17Z'
labels:
  - docs
dependencies: []
documentation:
  - knowledge/research/writing-for-agents.md
priority: low
ordinal: 55000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Gaps found in TASK-26 (knowledge/research/writing-for-agents.md §2) in templates/workspace/CLAUDE.md and the session-start hook: (1) the Toolkit pointer names docs/ but no branch, so say when to read workflow.md (moving work between stages: idea, change, slices, PR) and when conventions.md (adding a doc, frontmatter key or label); (2) rule 5 steers only by negation (PR descriptions never mention the factory): add the positive target; (3) a product-repo session at footprint none gets the domain-modeling redirect twice, from the hook line and rule 1 (decision-9 put it in both). Keep one copy in context per session without breaking decision-9's guarantee when the workspace has no CLAUDE.md. Check each edit with a smoke run of the reference tasks.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 The Toolkit pointer lists its branches and rule 5 states a positive target
- [ ] #2 A session at footprint none sees the domain-modeling redirect once, and AdapterTests cover it
<!-- AC:END -->
