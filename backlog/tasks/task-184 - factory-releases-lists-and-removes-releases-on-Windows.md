---
id: TASK-184
title: factory releases lists and removes releases on Windows
status: To Do
assignee: []
created_date: '2026-12-21T20:50:05Z'
updated_date: '2026-12-21T20:50:26Z'
labels:
  - build
  - launcher-other-os
dependencies:
  - TASK-41
references:
  - groma:releasescommand
  - groma:releases
documentation:
  - openspec/changes/launcher-other-os/specs/releases/spec.md
priority: low
ordinal: 202000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change launcher-other-os. factory releases refuses to run on Windows. What it reads assumes POSIX: it finds a release named in a setting only after a /, follows only paths that start with /, finds the newest release by an executable bin/factory, which Windows releases hold as bin/factory.cmd, and Directory.Delete fails on git's read-only objects in the skills clones.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 On Windows factory releases counts a release as in use when a setting names its folder with \ or /, and when it is the newest
- [ ] #2 factory releases --remove deletes a release with read-only files whole
- [ ] #3 ReleasesTests run on Windows in ci-other-os, skipping only the tests that need a terminal
<!-- AC:END -->
