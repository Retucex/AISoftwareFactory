---
id: TASK-192
title: Sessions in a folder of repos get the list of repos and their checkouts
status: Done
assignee: []
created_date: '2026-12-22T20:41:19Z'
updated_date: '2026-12-23T05:33:00Z'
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
  - openspec/changes/archive/2026-12-23-work-from-any-folder/specs/hook/spec.md
  - >-
    openspec/changes/archive/2026-12-23-work-from-any-folder/specs/copilot-adapter/spec.md
  - >-
    openspec/changes/archive/2026-12-23-work-from-any-folder/specs/doctor/spec.md
  - openspec/changes/archive/2026-12-23-work-from-any-folder/proposal.md
modified_files:
  - adapters/claude-code/README.md
  - adapters/copilot/README.md
  - docs/distribution.md
  - docs/user-guide.md
  - tools/factory/Factory.Cli/Commands/AdapterCommand.cs
  - tools/factory/Factory.Cli/Commands/CopilotAdapter.cs
  - tools/factory/Factory.Cli/Commands/HookCommand.cs
  - tools/factory/Factory.Cli/Program.cs
  - tools/factory/Factory.Tests/AdapterTests.cs
  - tools/factory/Factory.Tests/CopilotAdapterTests.cs
  - tools/factory/Factory.Tests/HookRunTests.cs
  - tools/factory/Factory.Tests/WorkspaceLookupTests.cs
priority: medium
ordinal: 210000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change work-from-any-folder. A session started in the folder that holds the repos has the rules but does not know which repos are registered, where each is, or that some belong to another workspace. The list is a hook of its own, factory hook repos, because each hook's output is cut at 10,000 characters and the instructions take most of that. A new hook reaches a machine only when the adapter is run again, so doctor says when it is missing.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 End-to-end tests cover each scenario of these requirements: in the delta spec hook, Repo list hook; in copilot-adapter, Session hooks and guard; in doctor, Missing hook reported
- [x] #2 factory adapter claude-code writes the hook once, also when run again, and --remove takes it out; tests cover both, and the form for Windows
- [x] #3 docs/user-guide.md says to run the adapter again after upgrading, and docs/distribution.md §5 and both adapters' READMEs name the hook
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
factory hook repos lists the repos of the workspace a folder of repos resolves to (id, footprint, recorded checkout), checked out ones first, then names the other workspaces with a checkout below the folder. Past 10,000 characters it says how many repos it leaves out and where their docs are, and gives another workspace's repos as a count. Both adapters write their hooks from one list, AdapterCommand.OurHooks, which doctor also compares the settings with: a hook that is not there is a warning naming the factory adapter command. A new hook is one line in that list plus its case in HookCommand.
<!-- SECTION:NOTES:END -->
