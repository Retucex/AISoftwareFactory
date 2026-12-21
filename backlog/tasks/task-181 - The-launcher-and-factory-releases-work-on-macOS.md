---
id: TASK-181
title: The launcher and factory releases work on macOS
status: Done
assignee: []
created_date: '2026-12-21T20:50:03Z'
updated_date: '2026-12-21T21:25:32Z'
labels:
  - build
  - launcher-other-os
dependencies:
  - TASK-41
references:
  - groma:launcher
  - groma:releasescommand
documentation:
  - openspec/changes/archive/2026-12-21-launcher-other-os/specs/install/spec.md
  - openspec/changes/archive/2026-12-21-launcher-other-os/specs/doctor/spec.md
  - openspec/changes/archive/2026-12-21-launcher-other-os/specs/releases/spec.md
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
- [x] #1 On macOS factory install writes launcher.sh to ~/.local/bin/factory and doctor checks it
- [x] #2 factory releases lists and removes releases on macOS
- [x] #3 LauncherTests and ReleasesTests run on macOS in ci-other-os (the terminal tests may still skip where util-linux script is missing)
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Install, doctor and the adapters use launcher.sh on macOS; factory releases runs there. launcher.sh now parses in bash 3.2 (macOS sh): a case pattern's ) inside $( ) ended the substitution. The releases tests keep a release a test did not get to remove (no terminal on macOS). Verified: ci-other-os 50901592632 green on macos-15 (LauncherTests, ReleasesTests, MachineCommandTests launcher tests ran; terminal tests skip there).
<!-- SECTION:FINAL_SUMMARY:END -->
