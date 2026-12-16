---
id: TASK-93
title: Doctor clones a missing referenced store into the shared stores folder
status: Done
assignee: []
created_date: '2026-12-16T18:48:44Z'
updated_date: '2026-12-16T19:52:02Z'
labels:
  - build
  - cli
  - referenced-stores
dependencies:
  - TASK-92
priority: medium
ordinal: 111000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice 2 of change referenced-stores (decision-14). When a git: store's id is not registered, doctor offers to clone it into stores/<id> under the factory data folder (FACTORY_HOME, else XDG_DATA_HOME/factory, else ~/.local/share/factory), at ref: when given, then registers it. --yes clones without asking; declined, --check or no terminal change nothing and name both fixes. Spec: requirement 'Referenced stores cloned when missing'.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Under --yes an unregistered git: store is cloned into <data folder>/stores/<id>, registered, and reported registered
- [x] #2 A store with ref: is cloned and checked out at that ref
- [x] #3 Declining the prompt clones nothing, names both fixes and counts as a problem
- [x] #4 distribution.md §3 and user-guide.md describe the clone
<!-- AC:END -->
