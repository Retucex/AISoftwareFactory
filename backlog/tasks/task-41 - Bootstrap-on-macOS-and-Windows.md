---
id: TASK-41
title: Bootstrap on macOS and Windows
status: In Progress
assignee: []
created_date: '2026-12-12T18:32:02Z'
updated_date: '2026-12-21T20:27:35Z'
labels:
  - build
dependencies:
  - TASK-38
  - TASK-39
modified_files:
  - docs/user-guide.md
  - tools/factory/Factory.Cli/Paths.cs
  - tools/factory/release/try-bootstrap.sh
  - .github/workflows/bootstrap.yml
  - .github/workflows/release.yml
  - CLAUDE.md
  - docs/distribution.md
  - tools/factory/Factory.Cli/Backlog/LinkCheck.cs
  - tools/factory/Factory.Cli/Commands/DoctorCommand.cs
  - tools/factory/Factory.Cli/Commands/InstallCommand.cs
  - tools/factory/Factory.Cli/Commands/ReleasesCommand.cs
  - tools/factory/Factory.Cli/Launcher.cs
  - tools/factory/Factory.Cli/Release.cs
  - tools/factory/Factory.Cli/Usage/ClaudeCode/SessionStarts.cs
  - tools/factory/Factory.Tests/CopilotAdapterTests.cs
  - tools/factory/Factory.Tests/FactoryRun.cs
  - tools/factory/Factory.Tests/LinkReviewTests.cs
  - tools/factory/bootstrap.sh
  - .gitattributes
  - tools/factory/bootstrap.ps1
ordinal: 49000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Extend the TASK-38 bootstrap to macOS (sh, shasum) and Windows (bootstrap.ps1: pick win-x64 or win-arm64, download, check sha256, hand off to the binary's install). Windows needs install ported to the binary first (TASK-39). The owner chose to ship Linux first (2026-12-12). Decision: decision-6.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 sh bootstrap installs and passes doctor on macOS x64 and arm64
- [ ] #2 bootstrap.ps1 installs and passes doctor on Windows x64
- [ ] #3 distribution.md and user-guide.md cover both
- [ ] #4 dotnet test passes on macOS and Windows in CI (moved from TASK-40)
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-15: macOS and Windows release builds are paused (their runners were often unavailable). This task restores the four commented matrix lines in .github/workflows/release.yml and the binary count in its release job.
<!-- SECTION:NOTES:END -->
