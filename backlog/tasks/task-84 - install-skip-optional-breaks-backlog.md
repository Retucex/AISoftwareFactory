---
id: TASK-84
title: install --skip-optional breaks backlog
status: Done
assignee: []
created_date: '2026-12-15T22:58:06Z'
updated_date: '2026-12-16T16:08:54Z'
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
- [x] #2 doctor fails when a pinned tool is installed but does not run
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Fixed: install always runs plain npm ci; --skip-optional only leaves optional tools unlinked (npm cannot omit one top-level optional package while keeping the others' optional deps). Checked: real install with --skip-optional into a scratch FACTORY_HOME, backlog --version prints 1.57.4, no groma link. Still open: AC 2 (doctor runs each tool), and a 0.2.1 release so the bootstrap workflow goes green.

v0.2.1 released with the fix (run 49669039813); bootstrap workflow green on x64 and arm64 (run 49669651053); this machine and personal-factory are on 0.2.1. Left: AC 2, doctor runs each pinned tool rather than reading its version.

AC 2: doctor now runs each pinned tool's --version once its package and link check out; a required tool that fails is FAIL and counts as missing (so doctor offers install), an optional one warns. Test: Doctor_fails_when_a_pinned_tool_is_installed_but_does_not_run. dotnet test 329/329, also against the AOT build; doctor --check on this machine's 0.2.1 all ok.
<!-- SECTION:NOTES:END -->
