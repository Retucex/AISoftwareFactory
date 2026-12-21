---
id: TASK-181
title: The launcher and factory releases work on macOS
status: In Progress
assignee: []
created_date: '2026-12-21T20:50:03Z'
updated_date: '2026-12-21T21:03:13Z'
labels:
  - build
  - launcher-other-os
dependencies:
  - TASK-41
references:
  - groma:launcher
  - groma:releasescommand
documentation:
  - openspec/changes/launcher-other-os/specs/install/spec.md
  - openspec/changes/launcher-other-os/specs/doctor/spec.md
  - openspec/changes/launcher-other-os/specs/releases/spec.md
modified_files:
  - tools/factory/Factory.Cli/Launcher.cs
  - tools/factory/Factory.Cli/launcher.sh
  - tools/factory/Factory.Cli/Commands/ReleasesCommand.cs
  - tools/factory/Factory.Tests/AdapterTests.cs
  - tools/factory/Factory.Tests/CopilotAdapterTests.cs
  - tools/factory/Factory.Tests/LauncherTests.cs
  - tools/factory/Factory.Tests/MachineCommandTests.cs
  - tools/factory/Factory.Tests/ReleasesTests.cs
priority: low
ordinal: 199000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change launcher-other-os. On macOS the bootstrap installs the toolkit, but install and doctor skip the launcher and factory releases refuses to run, so each shell names a release folder and old releases stay. launcher.sh is POSIX sh and macOS paths use /, so this is mostly lifting the Linux-only switches and running the tests there.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 On macOS factory install writes launcher.sh to ~/.local/bin/factory and doctor checks it
- [ ] #2 factory releases lists and removes releases on macOS
- [ ] #3 LauncherTests and ReleasesTests run on macOS in ci-other-os (the terminal tests may still skip where util-linux script is missing)
<!-- AC:END -->
