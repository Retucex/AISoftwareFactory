---
id: TASK-84
title: install --skip-optional breaks backlog
status: To Do
assignee: []
created_date: '2026-12-15T22:58:06Z'
updated_date: '2026-12-15T23:03:36Z'
labels:
  - bug
  - cli
dependencies: []
priority: high
ordinal: 92000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Since TASK-9, --skip-optional ran npm ci --omit=optional, which also drops backlog.md's platform binary (an optional dependency of backlog.md), so backlog cannot run. Shipped in v0.2.0; the bootstrap workflow (which passes --skip-optional) failed on it. doctor said ok, because it checks the installed version, not that the tool runs.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 install --skip-optional leaves a backlog that runs, and groma off PATH
- [ ] #2 doctor fails when a pinned tool is installed but does not run
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Fixed: install always runs plain npm ci; --skip-optional only leaves optional tools unlinked (npm cannot omit one top-level optional package while keeping the others' optional deps). Checked: real install with --skip-optional into a scratch FACTORY_HOME, backlog --version prints 1.57.4, no groma link. Still open: AC 2 (doctor runs each tool), and a 0.2.1 release so the bootstrap workflow goes green.

v0.2.1 released with the fix (run 49669039813); bootstrap workflow green on x64 and arm64 (run 49669651053); this machine and personal-factory are on 0.2.1. Left: AC 2, doctor runs each pinned tool rather than reading its version.
<!-- SECTION:NOTES:END -->
