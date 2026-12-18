---
id: TASK-152
title: 'Task template: one shape for the tasks agents and people write'
status: To Do
assignee: []
created_date: '2026-12-18T04:32:38Z'
updated_date: '2026-12-18T04:38:11Z'
labels:
  - docs
  - task-template
dependencies: []
references:
  - skills/factory-slice/SKILL.md
  - templates/agents/issue-tracker-backlog.md
documentation:
  - openspec/changes/task-template/specs/task-template/spec.md
  - openspec/changes/task-template/specs/init/spec.md
  - openspec/changes/task-template/specs/register/spec.md
priority: medium
ordinal: 170000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change task-template. Every task should have a solid description and good acceptance criteria, whoever writes it. Today what a task holds is described only in /factory-slice step 5 (slices), so fast-lane tasks and tasks asked for in passing depend on the session that wrote them: on 2026-12-17, 11 open tasks on this board had no criteria. Add one template that sets the bar, and point to it wherever tasks are created.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 templates/task.md gives the title form, what the description holds, how to write acceptance criteria, and when to set labels, docs, references, dependencies and priority
- [ ] #2 It covers a slice of a change and a fast-lane task, and says which parts a small task leaves out
- [ ] #3 A task created by following it needs only the backlog CLI, with no hand edit of the task file
- [ ] #4 /factory-slice, templates/agents/issue-tracker-backlog.md and the workspace CLAUDE.md template point to it, and the task shape is stated in one place only
- [ ] #5 docs/conventions.md lists the template, and the text follows conventions §7
- [ ] #6 templates/task.md shows a weak and a solid example of a description and of an acceptance criterion, and says to ask or mark a guess when the need is not known
- [ ] #7 The workspace CLAUDE.md template states the minimum (a description that gives the need, at least one checkable criterion); init and register end-to-end tests check the rendered text
- [ ] #8 This repo's CLAUDE.md states the same minimum and points to templates/task.md
<!-- AC:END -->
