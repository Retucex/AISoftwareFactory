---
id: TASK-41
title: Bootstrap on macOS and Windows
status: Done
assignee: []
created_date: '2026-12-12T18:32:02Z'
updated_date: '2026-12-21T20:43:14Z'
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
- [x] #1 sh bootstrap installs and passes doctor on macOS x64 and arm64
- [x] #2 bootstrap.ps1 installs and passes doctor on Windows x64
- [x] #3 distribution.md and user-guide.md cover both
- [x] #4 dotnet test passes on macOS and Windows in CI (moved from TASK-40)
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Built: bootstrap.sh runs on macOS (osx, arm64 also under Rosetta via hw.optional.arm64); bootstrap.ps1 (PowerShell 5.1 and 7) reads the CPU from the registry, downloads with Invoke-WebRequest, checks sha256, hands off to factory.exe install. Release matrix restored to six platforms (osx-x64 now on macos-15-intel, so its bootstrap runs natively); macOS and Windows x64 builds run release/try-bootstrap.sh: the new binary served from 127.0.0.1, a refused bad sha256, then the bootstrap into a throwaway home and doctor --check. bootstrap.yml checks the published release on macOS and Windows once the lockfile lists them.

Fixes found on the way: Paths.Which on Windows returned node's POSIX npm script (install could not start npm); usage --starts crashed on Windows for a session with no cwd; tests: .gitattributes eol=lf (CRLF raw strings), linked temp folder on macOS, .NET ignores USERPROFILE (tests set XDG dirs on Windows), read-only git objects, launcher-only expectations off Linux.

Verified 2026-12-21: dotnet test 739/739 locally (also with TMPDIR under a link); try-bootstrap linux-x64 locally; release dry run 50891769373 green on all six, try-bootstrap passing on osx-arm64, osx-x64, win-x64; ci-other-os 50890657469 green on macOS and Windows (the rerun of 50891770840 waits on a macOS runner). The published 0.6.0 has Linux binaries only: macOS and Windows users get the bootstrap with the next release. Launcher, factory releases and the adapters on macOS/Windows: TASK-180. The notice build-for-linux-only ends with this task.
<!-- SECTION:NOTES:END -->
