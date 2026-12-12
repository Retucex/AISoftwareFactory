---
id: TASK-38
title: 'Two-stage install: bootstrap downloads the factory binary, doctor checks it'
status: In Progress
assignee: []
created_date: '2026-12-12T02:59:45Z'
updated_date: '2026-12-12T18:32:06Z'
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
- [ ] #1 A fresh machine with only node, npm and git gets a working factory from the bootstrap
- [ ] #2 A binary with the wrong hash is refused and doctor reports it
- [ ] #3 distribution.md and user-guide.md describe the new install
- [ ] #4 Works on Linux x64 and arm64 (glibc); macOS and Windows are TASK-41
<!-- AC:END -->
