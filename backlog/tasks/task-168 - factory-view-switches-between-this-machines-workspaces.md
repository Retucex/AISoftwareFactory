---
id: TASK-168
title: factory view switches between this machine's workspaces
status: To Do
assignee: []
created_date: '2026-12-19T20:51:01Z'
labels:
  - ready-for-agent
  - build
dependencies: []
references:
  - knowledge/research/machine-wide-layout.md
priority: low
ordinal: 186000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Decision-18, point 4. factory view shows one workspace, so changing means quitting and starting it elsewhere, and outside a workspace it fails. Workspaces are not merged, since task ids collide. The owner's condition: build it only once someone uses two workspaces daily. Changes requirements: promote an OpenSpec change first.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Someone uses two workspaces daily, as a note on this task says, before work starts
- [ ] #2 A key in factory view lists the machine's workspaces and opens the chosen one
- [ ] #3 Outside a workspace, factory view offers the same list
- [ ] #4 docs/user-guide.md names the key
<!-- AC:END -->
