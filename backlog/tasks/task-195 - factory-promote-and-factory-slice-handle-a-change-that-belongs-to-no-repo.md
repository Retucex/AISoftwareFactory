---
id: TASK-195
title: factory-promote and factory-slice handle a change that belongs to no repo
status: Done
assignee: []
created_date: '2026-12-23T04:20:47Z'
updated_date: '2026-12-23T05:33:01Z'
labels:
  - ready-for-agent
  - build
  - global-work
dependencies:
  - TASK-193
documentation:
  - openspec/changes/archive/2026-12-23-global-work/specs/factory-skills/spec.md
  - openspec/changes/archive/2026-12-23-global-work/proposal.md
modified_files:
  - skills/factory-promote/SKILL.md
  - skills/factory-slice/SKILL.md
  - docs/user-guide.md
  - docs/conventions.md
priority: medium
ordinal: 213000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change global-work. A global idea that changes a requirement needs an OpenSpec change in the workspace itself, but a personal workspace has no openspec/ folder, so the promote skill has nowhere to write it. Its slices also need the global label, or factory index warns about each of them. A workspace with no registered repo, such as this one, does not use the label.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 In a scratch personal workspace with no openspec/, following the promote skill on an idea with empty repos creates the store and the change, and factory index validates it; the task notes hold the result
- [x] #2 Following the slice skill on that change gives tasks labelled with the change name and global; the task notes hold the result
- [x] #3 The slice skill says that slices in a workspace with no registered repo get no global label
- [x] #4 claude plugin validate skills passes, and docs/user-guide.md says where a global change goes
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Checked by following both skills as written in a scratch personal workspace (own HOME and XDG folders, real backlog and openspec 2.3.0, this checkout's factory) with one registered repo, shop, at footprint none.

Promote: an idea with repos: [] and a decision. The workspace had no openspec/. openspec init --tools none --no-animation . created openspec/config.yaml and no AI tool files; openspec new change, the proposal and one delta followed; openspec validate --strict passed. factory index --check exited 0 and went from 1 store validated to 2.

Slice: two slices approved (the obvious answer; nobody was asked), each labelled ready-for-agent, product-changelogs, global. factory tasks-md listed both, factory index --check exited 0 with no warning. With global removed from one, index warned that it names no repo and is not global.

In a second scratch workspace with no registered repo, a task without the label gave no warning, as the slice skill says.

The init command is explicit because openspec new change makes a root on its own when there is none, but says openspec init must still finish it. docs/conventions.md §2 said only team and org workspaces have an openspec/, so that line changed too.
<!-- SECTION:NOTES:END -->
