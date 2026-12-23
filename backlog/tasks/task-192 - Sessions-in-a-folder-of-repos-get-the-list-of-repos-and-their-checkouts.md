---
id: TASK-192
title: Sessions in a folder of repos get the list of repos and their checkouts
status: In Progress
assignee: []
created_date: '2026-12-22T20:41:19Z'
updated_date: '2026-12-23T05:23:28Z'
labels:
  - ready-for-agent
  - build
  - work-from-any-folder
dependencies:
  - TASK-191
references:
  - groma:hookcommand
  - groma:adaptercommand
  - groma:copilotadapter
  - groma:doctorcommand
documentation:
  - openspec/changes/work-from-any-folder/specs/hook/spec.md
  - openspec/changes/work-from-any-folder/specs/copilot-adapter/spec.md
  - openspec/changes/work-from-any-folder/specs/doctor/spec.md
  - openspec/changes/work-from-any-folder/proposal.md
priority: medium
ordinal: 210000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change work-from-any-folder. A session started in the folder that holds the repos has the rules but does not know which repos are registered, where each is, or that some belong to another workspace. The list is a hook of its own, factory hook repos, because each hook's output is cut at 10,000 characters and the instructions take most of that. A new hook reaches a machine only when the adapter is run again, so doctor says when it is missing.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 End-to-end tests cover each scenario of these requirements: in the delta spec hook, Repo list hook; in copilot-adapter, Session hooks and guard; in doctor, Missing hook reported
- [ ] #2 factory adapter claude-code writes the hook once, also when run again, and --remove takes it out; tests cover both, and the form for Windows
- [ ] #3 docs/user-guide.md says to run the adapter again after upgrading, and docs/distribution.md §5 and both adapters' READMEs name the hook
<!-- AC:END -->
