---
id: TASK-177
title: 'factory adapter copilot sets up Copilot CLI: skills, session context and guard'
status: Done
assignee: []
created_date: '2026-12-21T20:06:00Z'
updated_date: '2026-12-22T01:53:46Z'
labels:
  - build
  - ready-for-agent
  - copilot-adapter
dependencies: []
references:
  - groma:adaptercommand
  - groma:hookcommand
documentation:
  - knowledge/research/copilot-cli-adapter.md
  - >-
    openspec/changes/archive/2026-12-21-copilot-adapter/specs/copilot-adapter/spec.md
  - openspec/changes/archive/2026-12-21-copilot-adapter/specs/hook/spec.md
modified_files:
  - README.md
  - docs/distribution.md
  - docs/user-guide.md
  - tools/factory/Factory.Cli/Commands/AdapterCommand.cs
  - tools/factory/Factory.Cli/Commands/DoctorCommand.cs
  - tools/factory/Factory.Cli/Commands/HookCommand.cs
  - tools/factory/Factory.Cli/Program.cs
  - tools/factory/Factory.Tests/ReleasesTests.cs
  - adapters/copilot/README.md
  - tools/factory/Factory.Cli/Commands/CopilotAdapter.cs
  - tools/factory/Factory.Tests/CopilotAdapterTests.cs
priority: high
ordinal: 195000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change copilot-adapter. A person who works in GitHub Copilot CLI gets no factory skills, no workspace context and no footprint none guard. Copilot drops plain hook output, names edited files differently, and runs plugin skills only as /<plugin>:<skill>, so Claude Code's setup does not carry over as it is (knowledge/research/copilot-cli-adapter.md).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 End-to-end tests cover each scenario of the delta specs except the usage report
- [x] #2 In the real Copilot CLI, against a mock model, a session in a repo at none gets the workspace context, /factory-grill runs, and new factory files are refused for create and apply_patch
- [x] #3 The user guide says how to set up, start and remove the factory in Copilot CLI, and adapters/copilot/README.md lists what it writes and its limits
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
factory adapter copilot [--remove] lists the skills by folder (bare names, forks left out), writes the two session hooks and the guard, all with --json, and doctor and releases cover its settings. Checked in the real Copilot CLI 1.0.129 against a mock model: context and notices reach the model, /factory, /factory-grill and /implement run, factory files are refused for create and apply_patch with the reason, and edits pass when the launcher is gone. No real model was used.
<!-- SECTION:FINAL_SUMMARY:END -->
