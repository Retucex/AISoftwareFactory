---
id: TASK-183
title: The hooks the adapters write run on Windows
status: Done
assignee: []
created_date: '2026-12-21T20:50:04Z'
updated_date: '2026-12-21T21:25:33Z'
labels:
  - build
  - launcher-other-os
dependencies:
  - TASK-41
references:
  - groma:adaptercommand
documentation:
  - openspec/changes/archive/2026-12-21-launcher-other-os/specs/hook/spec.md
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
- [x] #1 On Windows factory adapter claude-code writes exec-form hooks and factory adapter copilot writes powershell hooks; Linux and macOS keep today's commands
- [x] #2 Doctor and factory releases find the program of a hook in either form
- [x] #3 Tests run on Windows in ci-other-os run each written hook (exec form directly, powershell with powershell -NoProfile -Command) and check its output, and check Copilot's guard exits 0 when its program is gone
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
On Windows the claude-code adapter writes exec-form hooks (command + args) and the copilot adapter powershell commands; the guard runs its program only when Test-Path finds it. AdapterCommand.OurProgram reads every form for doctor, releases and --remove. Paths.Home takes USERPROFILE first on Windows: .NET asked Windows, so under test the adapters wrote to the runner's real profile. HookRunTests run each written hook as the tool would (exec directly, powershell.exe -Command, else /bin/sh -c) against a working copy of the factory: green on windows-2025 in 50901592632.
<!-- SECTION:FINAL_SUMMARY:END -->
