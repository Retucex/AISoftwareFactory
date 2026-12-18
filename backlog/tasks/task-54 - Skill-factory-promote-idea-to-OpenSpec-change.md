---
id: TASK-54
title: 'Skill: /factory-promote, idea to OpenSpec change'
status: To Do
assignee: []
created_date: '2026-12-14T19:46:39Z'
updated_date: '2026-12-18T00:16:02Z'
labels:
  - build
dependencies:
  - TASK-135
ordinal: 62000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
workflow.md §8: turns a shaped idea in knowledge/ideas/ into an OpenSpec change in the §2 proposal shape (decision on TASK-15), and for a new product creates its repo. Done by hand today (TASK-6.6). Write it to writing-for-agents' SKILL-MECHANICS (decision-10): user-invoked, one-line human-facing description.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Skill writes an OpenSpec change from an idea doc, in the §2 proposal shape
- [ ] #2 For a new product, it creates the repo
- [ ] #3 docs/user-guide.md updated (TASK-32)
- [ ] #4 Proposal opens What Changes with the Decisions: line and names each decision's change:<name> link
- [ ] #5 Delta specs follow OpenSpec's rules (MODIFIED copies the whole requirement; requirements under 500 characters) and the change passes openspec validate --strict
- [ ] #6 Sets the idea doc to status promoted and rebuilds the index
<!-- AC:END -->
