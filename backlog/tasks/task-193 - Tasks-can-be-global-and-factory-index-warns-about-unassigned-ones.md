---
id: TASK-193
title: Tasks can be global, and factory index warns about unassigned ones
status: Done
assignee: []
created_date: '2026-12-23T04:20:46Z'
updated_date: '2026-12-23T05:33:00Z'
labels:
  - ready-for-agent
  - build
  - global-work
dependencies:
  - TASK-190
references:
  - groma:indexcommand
  - groma:linkcheck
  - groma:registercommand
  - groma:workgraph
documentation:
  - openspec/changes/archive/2026-12-23-global-work/specs/item-ownership/spec.md
  - openspec/changes/archive/2026-12-23-global-work/specs/index/spec.md
  - openspec/changes/archive/2026-12-23-global-work/specs/register/spec.md
  - openspec/changes/archive/2026-12-23-global-work/proposal.md
modified_files:
  - docs/conventions.md
  - docs/user-guide.md
  - docs/workflow.md
  - groma/systems/aisoftwarefactory/containers/factory/components/itemowners.md
  - templates/agents/issue-tracker-backlog.md
  - templates/agents/issue-tracker-github.md
  - templates/task.md
  - templates/workspace/CLAUDE.md
  - tools/factory/Factory.Cli/Backlog/LinkCheck.cs
  - tools/factory/Factory.Cli/Commands/IndexCommand.cs
  - tools/factory/Factory.Cli/Commands/RegisterCommand.cs
  - tools/factory/Factory.Cli/ItemOwners.cs
  - tools/factory/Factory.Tests/IndexFullRepoTests.cs
  - tools/factory/Factory.Tests/ItemOwnersTests.cs
  - tools/factory/Factory.Tests/LinkCheckTests.cs
  - tools/factory/Factory.Tests/RegisterTests.cs
priority: medium
ordinal: 211000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change global-work. Some work belongs to no repo, and today such a task looks the same as one whose repo label was forgotten. The label global says it on purpose, and factory index warns about an open task with neither. This slice also builds the one rule for what a task, doc, decision, change or spec belongs to (item-ownership), which the view and factory next use later. It waits for TASK-190 because both add a line to the workspace CLAUDE.md template, which has a size limit.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 End-to-end tests cover each scenario of the index and register deltas, on a workspace with registered repos and on one with none
- [x] #2 Unit tests cover each scenario of the delta spec item-ownership
- [x] #3 The workspace CLAUDE.md template and templates/agents/issue-tracker-*.md ask for a repo name or global on every task, and the hook output still passes the size test of TASK-186
- [x] #4 docs/workflow.md §4, docs/conventions.md §4 and §5 and docs/user-guide.md describe the label and what counts as global
- [x] #5 factory index --check on this repo, which registers no repo, reports no unassigned task
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
The ownership rule is ItemOwners (tools/factory/Factory.Cli/ItemOwners.cs): OfTask, OfDoc, OfDecision and OfStore each give an ItemOwner with Repos, Global and Unassigned. It reads nothing, so the caller passes the registered names, and the repo whose own board or store holds the item. factory index uses it for its two new warnings (LinkCheck.Owners), on the workspace's own board only. factory work still finds a task's repos itself (WorkCommand.ReposOf); on a repo's own board it also counts repo labels, which ItemOwners does not.
<!-- SECTION:NOTES:END -->
