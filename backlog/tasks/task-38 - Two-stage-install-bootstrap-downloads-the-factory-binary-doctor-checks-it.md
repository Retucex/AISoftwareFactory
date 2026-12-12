---
id: TASK-38
title: 'Two-stage install: bootstrap downloads the factory binary, doctor checks it'
status: Done
assignee: []
created_date: '2026-12-12T02:59:45Z'
updated_date: '2026-12-12T18:36:08Z'
labels:
  - build
dependencies:
  - TASK-37
ordinal: 46000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
A small sh bootstrap (and a PowerShell one for Windows) picks the platform, downloads the binary named in the lockfile, checks its sha256 and puts it in <release>/bin. Then the binary runs the rest of install. doctor checks the installed binary's hash. In a checkout with the SDK, a local build can stand in. Decision: decision-6. Research: knowledge/research/factory-cli-language.md.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A fresh machine with only node, npm and git gets a working factory from the bootstrap
- [x] #2 A binary with the wrong hash is refused and doctor reports it
- [x] #3 distribution.md and user-guide.md describe the new install
- [x] #4 Works on Linux x64 and arm64 (glibc); macOS and Windows are TASK-41
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Built tools/factory/bootstrap.sh (Linux): picks linux-x64/arm64, refuses macOS/Windows (TASK-41) and musl, downloads the lockfile's binary with curl, wget or node fetch, checks sha256, then runs factory install with FACTORY_BIN set to it. install copies it into the release and, when its sha256 is not the lockfile's, leaves <binary>.local-build so doctor warns instead of failing. doctor_binary checks the release binary's sha256 for this platform; fix hint: rerun bootstrap. The rest of install is still shell until TASK-39 ports it; bootstrap should then hand off to the binary.

Verified 2026-12-12: test.sh 35/35 (5 new: local build marked, bootstrap installs, doctor checks sha256, changed binary fails doctor, bad lockfile hash refused); dotnet test 73/73; fresh node:22-bookworm-slim + git (no curl/wget, so node download) on this machine (x64); bootstrap workflow run 49010867679 green on x64 and arm64 runners. Owner chose Linux only for now (macOS and Windows -> TASK-41).
<!-- SECTION:NOTES:END -->
