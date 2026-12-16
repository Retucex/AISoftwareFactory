---
id: TASK-111
title: Decide whether a workspace has its own groma map
status: To Do
assignee: []
created_date: '2026-12-16T21:29:45Z'
labels:
  - decision
dependencies: []
priority: low
ordinal: 129000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
conventions §5.1 already defines groma:<element-id> for a map at the workspace root, but no workspace has one, and a workspace holds no product code. Decide whether a workspace (this toolkit repo included, which does hold the factory CLI's code) gets a groma/ at its root, who sets it up (init, factory map with no repo), and record it as a decision. If yes, add it to change groma-maps or the next change.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Decision recorded with backlog decision create, or the groma:<element-id> form removed from conventions §5.1
<!-- AC:END -->
