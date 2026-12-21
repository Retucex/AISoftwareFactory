---
id: TASK-183
title: The hooks the adapters write run on Windows
status: In Progress
assignee: []
created_date: '2026-12-21T20:50:04Z'
updated_date: '2026-12-21T21:06:25Z'
labels:
  - build
  - launcher-other-os
dependencies:
  - TASK-41
references:
  - groma:adaptercommand
documentation:
  - openspec/changes/launcher-other-os/specs/hook/spec.md
modified_files:
  - tools/factory/Factory.Cli/Commands/AdapterCommand.cs
  - tools/factory/Factory.Cli/Commands/CopilotAdapter.cs
  - tools/factory/Factory.Cli/Paths.cs
  - tools/factory/Factory.Cli/Machine.cs
  - tools/factory/Factory.Cli/Usage/ClaudeCode/SessionLog.cs
  - tools/factory/Factory.Cli/Usage/ShellDocReads.cs
  - tools/factory/Factory.Tests/HookRunTests.cs
  - tools/factory/Factory.Tests/FactoryRun.cs
priority: low
ordinal: 201000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change launcher-other-os (decision-22). On Windows Claude Code runs a hook's command in Git Bash, or in PowerShell when Git Bash is missing, where a quoted path followed by arguments is no command. Copilot CLI runs it in PowerShell, where its guard's test ! -x fails, and a failing PreToolUse hook denies every edit. Claude Code's exec form (program in command, arguments in args) needs no shell and lets the edit through when the program is missing; Copilot gets a powershell command that runs the program only when it is there.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 On Windows factory adapter claude-code writes exec-form hooks and factory adapter copilot writes powershell hooks; Linux and macOS keep today's commands
- [ ] #2 Doctor and factory releases find the program of a hook in either form
- [ ] #3 Tests run on Windows in ci-other-os run each written hook (exec form directly, powershell with powershell -NoProfile -Command) and check its output, and check Copilot's guard exits 0 when its program is gone
<!-- AC:END -->
