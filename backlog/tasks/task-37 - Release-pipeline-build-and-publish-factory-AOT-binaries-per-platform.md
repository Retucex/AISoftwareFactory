---
id: TASK-37
title: 'Release pipeline: build and publish factory AOT binaries per platform'
status: To Do
assignee: []
created_date: '2026-12-12T02:59:44Z'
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
- [ ] #1 A release build produces all six binaries and attaches them to the release
- [ ] #2 factory.lock.yml lists each binary's URL and sha256, and the conventions doc describes the new fields
- [ ] #3 The Linux binary runs on the oldest distro the toolkit supports (named in distribution.md)
<!-- AC:END -->
