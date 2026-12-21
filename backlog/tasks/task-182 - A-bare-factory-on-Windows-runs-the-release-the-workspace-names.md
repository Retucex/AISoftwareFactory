---
id: TASK-182
title: A bare factory on Windows runs the release the workspace names
status: In Progress
assignee: []
created_date: '2026-12-21T20:50:04Z'
updated_date: '2026-12-21T20:57:55Z'
labels:
  - build
  - launcher-other-os
dependencies:
  - TASK-41
references:
  - groma:launcher
  - groma:installcommand
  - groma:doctorcommand
documentation:
  - openspec/changes/launcher-other-os/specs/install/spec.md
  - openspec/changes/launcher-other-os/specs/doctor/spec.md
modified_files:
  - .github/workflows/bootstrap.yml
  - .github/workflows/ci-other-os.yml
  - tools/factory/Factory.Cli/Commands/DoctorCommand.cs
  - tools/factory/Factory.Cli/Commands/InstallCommand.cs
  - tools/factory/Factory.Cli/Launcher.cs
  - tools/factory/Factory.Cli/Program.cs
  - tools/factory/Factory.Cli/Releases.cs
  - tools/factory/Factory.Tests/FactoryRun.cs
  - tools/factory/Factory.Tests/LauncherChoiceTests.cs
  - tools/factory/Factory.Tests/LauncherCopyTests.cs
priority: low
ordinal: 200000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change launcher-other-os (decision-22). On Windows there is no launcher: each shell runs a release's bin/factory.cmd by path, and an upgrade leaves it behind. The launcher there is a copy of factory.exe at ~/.local/bin/factory.exe; run from that folder, it picks the release as launcher.sh does and runs it as a child process. The release choice moves into one C# function whose unit tests mirror LauncherTests' cases. Git Bash finds factory.exe by its bare name; cmd and PowerShell do too once the folder is on PATH.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 factory install on Windows writes ~/.local/bin/factory.exe, replaces an older copy by its launcher number, leaves a newer one or another program, and prints the PowerShell line that adds the folder to the user PATH
- [ ] #2 The launcher copy runs the release the nearest factory.yml names, else the newest, the newest for factory hook, passes every argument and returns the exit code; unit tests cover each LauncherTests case
- [ ] #3 An end-to-end test runs the AOT build copied to the launcher path against stand-in releases (FACTORY_BIN), and the bootstrap workflow's Windows job runs a bare factory version after the install
- [ ] #4 doctor checks the Windows launcher as on Linux
<!-- AC:END -->
