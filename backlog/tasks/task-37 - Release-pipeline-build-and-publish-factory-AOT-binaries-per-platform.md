---
id: TASK-37
title: 'Release pipeline: build and publish factory AOT binaries per platform'
status: Done
assignee: []
created_date: '2026-12-12T02:59:44Z'
updated_date: '2026-12-12T18:27:00Z'
labels:
  - build
dependencies:
  - TASK-35
ordinal: 45000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
CI builds the AOT binary for linux-x64, linux-arm64, osx-x64, osx-arm64, win-x64 and win-arm64. Native AOT does not cross-compile across operating systems, so it needs a runner per OS, and Linux builds on an old enough distro for glibc. Each release hosts the binaries and writes their sha256 into factory.lock.yml. Decision: decision-6. Research: knowledge/research/factory-cli-language.md.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A release build produces all six binaries and attaches them to the release
- [x] #2 factory.lock.yml lists each binary's URL and sha256, and the conventions doc describes the new fields
- [x] #3 The Linux binary runs on the oldest distro the toolkit supports (named in distribution.md)
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Built: .github/workflows/release.yml (workflow_dispatch: version, dry_run default true), tools/factory/release/{linux-deps,build,write-lock}.sh. Linux builds in almalinux:8 (glibc 2.28; Node 22 needs the same floor); osx-x64 and win-arm64 cross-arch on macos-15 and windows-2025. build.sh runs dotnet test, publishes, reruns the tests against the AOT binary when it runs, and on Linux fails if it needs glibc > 2.28. Release job writes toolkit + binaries (platform, url, sha256) into factory.lock.yml, commits to main, tags v<version>, creates the GitHub release with the six binaries and SHA256SUMS. Verified locally: linux-x64 built in almalinux:8 (73/73 tests on JIT and AOT, needs glibc 2.25) and runs on debian:10; write-lock.sh replaces the section idempotently. Not yet verified: the workflow on GitHub (dry run, then a real release) - needs the owner's go-ahead. actionlint was not run. Docs: distribution.md §1.1 (fields, platforms, glibc floor) and §1.2 (releasing); CLAUDE.md line.

2026-12-12: GitHub dry run 49008934823 passed on all six platforms. Five ran their AOT binary and the e2e tests against it (osx-x64 under Rosetta); win-arm64 is built but not run (x64 runner). Both Linux binaries need glibc 2.25 (floor 2.28). Earlier dry runs found a Windows-only bug: the e2e harness decoded the CLI's UTF-8 output with the console code page (fixed; CLI stderr is now UTF-8 on every OS too). Also: fail-fast off, test failures logged in full. actionlint not run (docker was not allowed); workflow reviewed by hand. AC #2: the lockfile fields are documented in distribution.md §1.1, the lockfile's spec. Left: AC #1, a real release (dry_run off), which needs the owner's go-ahead and a version.

2026-12-12: released v0.1.0 (run 49009709353): six binaries + SHA256SUMS on https://github.com/Retucex/AISoftwareFactory/releases/tag/v0.1.0; the release commit 154a1bb wrote binaries (platform, url, sha256) into factory.lock.yml. Downloaded factory-linux-x64 matches its lockfile sha256.
<!-- SECTION:NOTES:END -->
