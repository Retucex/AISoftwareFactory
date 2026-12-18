---
id: TASK-152
title: 'Task template: one shape for the tasks agents and people write'
status: To Do
assignee: []
created_date: '2026-12-18T04:32:38Z'
labels:
  - docs
dependencies: []
references:
  - skills/factory-slice/SKILL.md
  - templates/agents/issue-tracker-backlog.md
priority: medium
ordinal: 170000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
templates/ covers ideas, questions, research and repo docs, but not tasks. The shape of a task is only described in /factory-slice step 5 (slices) and in the tracker doc's create command, so fast-lane tasks and tasks written by hand have no shared shape. Add one template they all point to.

A template's rules are a toolkit requirement (docs/workflow.md §2), so promote this to an OpenSpec change before building, and add its label here.

> [!question] Guess
> The template is a markdown file in templates/ that shows how to fill the fields of `backlog task create` (Backlog.md writes the task file itself). It covers both a slice and a fast-lane task, and stays short enough not to slow down a small task.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 templates/task.md gives the title form, what the description holds, how to write acceptance criteria, and when to set labels, docs, references, dependencies and priority
- [ ] #2 It covers a slice of a change and a fast-lane task, and says which parts a small task leaves out
- [ ] #3 A task created by following it needs only the backlog CLI, with no hand edit of the task file
- [ ] #4 /factory-slice, templates/agents/issue-tracker-backlog.md and the workspace CLAUDE.md template point to it, and the task shape is stated in one place only
- [ ] #5 docs/conventions.md lists the template, and the text follows conventions §7
<!-- AC:END -->
