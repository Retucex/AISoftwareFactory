---
id: TASK-195
title: factory-promote and factory-slice handle a change that belongs to no repo
status: In Progress
assignee: []
created_date: '2026-12-23T04:20:47Z'
updated_date: '2026-12-23T05:23:28Z'
labels:
  - ready-for-agent
  - build
  - global-work
dependencies:
  - TASK-193
documentation:
  - openspec/changes/global-work/specs/factory-skills/spec.md
  - openspec/changes/global-work/proposal.md
priority: medium
ordinal: 213000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change global-work. A global idea that changes a requirement needs an OpenSpec change in the workspace itself, but a personal workspace has no openspec/ folder, so the promote skill has nowhere to write it. Its slices also need the global label, or factory index warns about each of them. A workspace with no registered repo, such as this one, does not use the label.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 In a scratch personal workspace with no openspec/, following the promote skill on an idea with empty repos creates the store and the change, and factory index validates it; the task notes hold the result
- [ ] #2 Following the slice skill on that change gives tasks labelled with the change name and global; the task notes hold the result
- [ ] #3 The slice skill says that slices in a workspace with no registered repo get no global label
- [ ] #4 claude plugin validate skills passes, and docs/user-guide.md says where a global change goes
<!-- AC:END -->
