---
id: TASK-2
title: Backlog.md tracker doc for the Pocock skills
status: Done
assignee: []
created_date: '2026-12-11T01:36:31Z'
updated_date: '2026-12-11T02:32:45Z'
labels:
  - build
  - ready-for-agent
dependencies: []
documentation:
  - docs/workflow.md
  - knowledge/research/tool-hands-on-checks.md
priority: high
ordinal: 2000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Write the 'Other' issue-tracker doc mapping skill operations (create, list, label, comment, close) to backlog CLI commands, with a Wayfinding operations section (parent/child, --dep, --ready, assignee claims).
<!-- SECTION:DESCRIPTION:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
templates/agents/issue-tracker-backlog.md: the Other tracker doc for the Pocock skills, every command checked against backlog 1.57.4 in a scratch repo. Found: --ready lists only To Do; an archived task that never reached Done still blocks its dependents (the doc says to drop it from their deps first); a parent cannot be set after creation; map decisions go in the map's notes via --append-notes. Linked from workflow.md §3.
<!-- SECTION:NOTES:END -->
