---
id: TASK-190
title: factory work gives a task's context from any folder
status: Done
assignee: []
created_date: '2026-12-22T20:41:18Z'
updated_date: '2026-12-23T05:32:59Z'
labels:
  - ready-for-agent
  - build
  - work-from-any-folder
dependencies:
  - TASK-186
  - TASK-187
references:
  - groma:program
  - groma:repos
  - groma:machine
  - groma:board
  - groma:noticescommand
  - groma:workcommand
  - groma:hookcommand
documentation:
  - openspec/changes/archive/2026-12-23-work-from-any-folder/specs/work/spec.md
  - openspec/changes/archive/2026-12-23-work-from-any-folder/proposal.md
modified_files:
  - docs/conventions.md
  - docs/user-guide.md
  - groma/systems/aisoftwarefactory/containers/factory/components/workcommand.md
  - skills/factory/SKILL.md
  - templates/workspace/CLAUDE.md
  - tools/bench/adapters/claude-code.mjs
  - tools/factory/Factory.Cli/Commands/HookCommand.cs
  - tools/factory/Factory.Cli/Commands/NoticesCommand.cs
  - tools/factory/Factory.Cli/Commands/WorkCommand.cs
  - tools/factory/Factory.Cli/Program.cs
  - tools/factory/Factory.Tests/MachineCommandTests.cs
  - tools/factory/Factory.Tests/WorkTests.cs
priority: high
ordinal: 208000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change work-from-any-folder. A session started in one repo that takes a task of another keeps the first one's notices, never sees the second's, and is not told where its code is checked out: only a file in the machine's config says. factory work <task> prints that context, and the workspace's instructions and the /factory skill tell agents to run it before a task. It uses the checkout it runs in when that is the task's repo, as next does, else the recorded one. Task IDs can be the same on two boards.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 End-to-end tests cover each scenario of the delta spec work, with real git checkouts at none, specs and full
- [x] #2 The hook's output with the template, the new rule included, still passes the size test of TASK-186
- [x] #3 docs/user-guide.md §4 describes the command, docs/conventions.md §5.2 lists the files it reads, and the usage text names it
- [x] #4 The groma map has the new command (factory map .)
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-23: factory work [--repo NAME] [--workspace DIR] <task>, in WorkCommand.cs. WorkTests has a test for each scenario of the delta spec, on git checkouts at none, specs and full; the full suite passes on the build and on the AOT binary (851 each). The template's rule adds 247 characters to the hook's output, about 8,520 against the test's 9,000. Beyond the spec: --repo workspace picks a task on the workspace's own board when a repo's board has the same ID, which neither option could otherwise do; a repo's own board comes before the workspace's tasks labelled with its name; in a repo no workspace registers, every listed workspace is searched. The bench allows the new command; no agent run of the bench was made (it costs money).
<!-- SECTION:NOTES:END -->
