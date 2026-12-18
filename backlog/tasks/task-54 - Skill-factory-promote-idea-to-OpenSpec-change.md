---
id: TASK-54
title: 'Skill: /factory-promote, idea to OpenSpec change'
status: Done
assignee: []
created_date: '2026-12-14T19:46:39Z'
updated_date: '2026-12-18T04:26:06Z'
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
- [x] #1 Skill writes an OpenSpec change from an idea doc, in the §2 proposal shape
- [x] #2 For a new product, it creates the repo
- [x] #3 docs/user-guide.md updated (TASK-32)
- [x] #4 Proposal opens What Changes with the Decisions: line and names each decision's change:<name> link
- [x] #5 Delta specs follow OpenSpec's rules (MODIFIED copies the whole requirement; requirements under 500 characters) and the change passes openspec validate --strict
- [x] #6 Sets the idea doc to status promoted and rebuilds the index
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
skills/factory-promote writes the proposal and delta specs from an idea doc, and NEW-PRODUCT.md covers creating and registering a repo. Smoke run on an idea for a registered repo passed, validated with --strict; a first run had turned an out-of-scope item into a requirement, fixed and rechecked. New product: the session's permissions blocked git init, so its commands were checked by hand in a fixture, not by an agent end to end. Naming decisions on the Decisions: line and linking them back was not exercised (the idea had none).
<!-- SECTION:FINAL_SUMMARY:END -->
