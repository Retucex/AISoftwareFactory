---
id: TASK-166
title: A bare factory runs the version the workspace names, after an upgrade too
status: Done
assignee: []
created_date: '2026-12-19T20:50:58Z'
updated_date: '2026-12-19T20:59:16Z'
labels:
  - ready-for-agent
  - build
  - factory-launcher
dependencies: []
references:
  - knowledge/research/machine-wide-layout.md
  - groma:launcher
  - groma:pathcommand
documentation:
  - openspec/changes/archive/2026-12-19-factory-launcher/specs/doctor/spec.md
  - openspec/changes/archive/2026-12-19-factory-launcher/specs/hook/spec.md
  - openspec/changes/archive/2026-12-19-factory-launcher/specs/init/spec.md
  - openspec/changes/archive/2026-12-19-factory-launcher/specs/install/spec.md
modified_files:
  - adapters/claude-code/README.md
  - docs/distribution.md
  - docs/user-guide.md
  - knowledge/research/machine-wide-layout.md
  - templates/workspace/CLAUDE.md
  - tools/bench/lib.mjs
  - tools/factory/Factory.Cli/Commands/AdapterCommand.cs
  - tools/factory/Factory.Cli/Commands/DoctorCommand.cs
  - tools/factory/Factory.Cli/Commands/InitCommand.cs
  - tools/factory/Factory.Cli/Commands/InstallCommand.cs
  - tools/factory/Factory.Cli/Factory.Cli.csproj
  - tools/factory/Factory.Cli/Program.cs
  - tools/factory/Factory.Cli/Rendered.cs
  - tools/factory/Factory.Tests/AdapterTests.cs
  - tools/factory/Factory.Tests/FactoryRun.cs
  - tools/factory/Factory.Tests/MachineCommandTests.cs
  - tools/factory/Factory.Tests/RefreshTests.cs
  - tools/factory/Factory.Cli/Commands/PathCommand.cs
  - tools/factory/Factory.Cli/Launcher.cs
  - tools/factory/Factory.Cli/launcher.sh
  - tools/factory/Factory.Tests/LauncherTests.cs
priority: medium
ordinal: 184000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Decision-18, point 2. Each shell needs an eval line naming a version, and the Claude Code hooks and workspace CLAUDE.md files hold a release's absolute path, so every upgrade leaves stale paths behind. The decision: a launcher at ~/.local/bin/factory runs the version the nearest factory.yml names, else the newest installed. It covers factory only, so it shadows no tool the person installed. Changes requirements: promote an OpenSpec change first. Linux only until TASK-41.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 With ~/.local/bin on PATH and no eval line, factory in a workspace runs the version its factory.yml names, and the newest installed one elsewhere
- [x] #2 When the named version is not installed, the launcher says how to install it
- [x] #3 Hooks and rendered files that named a release's path name the launcher, so upgrading the toolkit does not change them
- [x] #4 The guess that agents' shells have ~/.local/bin on PATH is checked for Claude Code, and doctor says when it is not there
- [x] #5 docs/user-guide.md and docs/distribution.md describe the new way to reach factory
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
The launcher, factory path, hooks through the launcher and doctor's checks are built (Linux only). Two choices made while building: hooks always run the newest installed release, since they serve every repo on the machine; and the skills are still registered from one release's folder, so factory adapter claude-code still runs again after an upgrade. Checked: full suite (242, 87 and 318), the launcher, adapter and machine tests against the native build, the bench's 25 unit tests, and the launcher on the owner's real 0.4.0 and 0.5.0 releases in a throwaway home (about 6 ms per call). PATH guess checked for Claude Code on one machine; doctor warns when the folder is missing. Not in a release yet, and not installed on the owner's machine.
<!-- SECTION:NOTES:END -->
