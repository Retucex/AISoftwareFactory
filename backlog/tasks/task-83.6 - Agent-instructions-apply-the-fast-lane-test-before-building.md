---
id: TASK-83.6
title: Agent instructions apply the fast-lane test before building
status: To Do
assignee: []
created_date: '2026-12-16T16:32:30Z'
labels:
  - build
  - openspec-checks
dependencies:
  - TASK-83.2
documentation:
  - openspec/changes/openspec-checks/proposal.md
parent_task_id: TASK-83
priority: high
ordinal: 100000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Specs: init 'Fast-lane test in the workspace instructions', register 'Fast-lane test in the tracker doc'. Edit templates/workspace/CLAUDE.md and templates/agents/issue-tracker-backlog.md (writing-for-agents, conventions §7), and add the same rule to the toolkit's own CLAUDE.md.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Both templates and the toolkit CLAUDE.md tell the agent to apply the fast-lane test before building, and what to do when a task changes a requirement with no change label
- [ ] #2 Template tests and refresh still pass
<!-- AC:END -->
