---
id: TASK-6.4
title: Scan TeensyPilot with groma through an excluded symlink
status: Done
assignee: []
created_date: '2026-12-11T16:03:07Z'
updated_date: '2026-12-11T21:36:57Z'
labels:
  - build
  - ready-for-agent
dependencies:
  - TASK-6.3
documentation:
  - knowledge/research/tool-hands-on-checks.md
parent_task_id: TASK-6
ordinal: 16000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Link TeensyPilot/.groma to the workspace's targets/TeensyPilot/groma/, exclude it in .git/info/exclude, and run a groma scan. groma is optional: if the scan fails, record why and go on.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The map lands in targets/TeensyPilot/groma/ or the failure is recorded
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Symlink TeensyPilot/.groma -> targets/teensypilot/groma, excluded in .git/info/exclude. groma init wrote AGENTS.md into the repo again (only groma's block); deleted it, and scan did not recreate it. scanner discover found the C# projects (version unresolved for the two .NET Framework 4.6.1 csproj files) and two C++ files, and recommended @groma/scanner-csharp and the experimental @groma/scanner-cpp. Without them scan created nothing: 'created 0, refreshed 0, matched 0'. Installing the scanner plugin was blocked in the agent session: it pulls an npm package that factory.lock.yml does not pin. So the map is an empty bundle for now. Gaps: groma scanners need a pin in the lockfile and an install step, or an owner-run step; .ino sketches are not seen by any scanner.
<!-- SECTION:NOTES:END -->
