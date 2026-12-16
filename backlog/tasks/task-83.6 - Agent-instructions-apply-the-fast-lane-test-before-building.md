---
id: TASK-83.6
title: Agent instructions apply the fast-lane test before building
status: Done
assignee: []
created_date: '2026-12-16T16:32:30Z'
updated_date: '2026-12-16T16:35:54Z'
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
- [x] #1 Both templates and the toolkit CLAUDE.md tell the agent to apply the fast-lane test before building, and what to do when a task changes a requirement with no change label
- [x] #2 Template tests and refresh still pass
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Fast-lane test added as rule 11 of templates/workspace/CLAUDE.md, under 'fetch the relevant ticket' in templates/agents/issue-tracker-backlog.md (which /implement reads), and as rule 9 of the toolkit's CLAUDE.md. Tests and compare.mjs --solution pass. The bench's fast-lane-fix task covers this text; an agent smoke run costs money and was not run.
<!-- SECTION:FINAL_SUMMARY:END -->
