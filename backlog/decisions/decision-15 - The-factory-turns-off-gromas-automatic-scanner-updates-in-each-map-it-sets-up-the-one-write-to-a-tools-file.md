---
id: decision-15
title: >-
  The factory turns off groma's automatic scanner updates in each map it sets
  up, the one write to a tool's file
date: '2026-12-16T22:25:33Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
groma 0.8.0 moves a map's scanners to their newest compatible release on its own: after each groma scan (and full-screen groma view), a detached groma scanner refresh rewrites config.json a few seconds after the command exits. On TeensyPilot it moved @groma/scanner-csharp from the lockfile's 0.2.3 to 0.2.4 every time (TASK-105, knowledge/research/tool-hands-on-checks.md). So a re-pin after the scan does not hold, and maps drift off factory.lock.yml (decision-2). groma's documented automaticUpdates setting (default true) in the map's config.json turns this off, and false held the pin through repeated scans; but only groma's interactive Plugins screen sets it, no command does. docs/conventions.md rule 4 allowed no write to a tool's files.

### Related

- change:groma-maps: builds this decision
- TASK-105: the trial that found the drift
- TASK-106: register sets up the map
- TASK-107: factory map
- TASK-112: the upstream ask for a command
- decision-2: the pins this keeps
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
When register or factory map sets up or refreshes a map, the factory sets automaticUpdates to false in the map's config.json, writing that one key and keeping the rest of the file as groma wrote it. Scanner versions then change only through groma plugin add or groma plugin update, at the lockfile's versions. This is the one listed write exception to conventions rule 4 (§5.2); it retires when groma offers a command for the setting (TASK-112).
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
- Maps keep the lockfile's scanner versions between factory map runs, so index's off-pin warning means a real change.
- Scanner bumps come with toolkit releases, like every other pin.
- A person who turns automatic updates back on in groma's Plugins screen gets them until the next factory map, which turns them off again.
- If a groma release renames or drops the key, the write does nothing and the drift returns; the off-pin warning in index shows it.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
- Keep rule 4 and only re-pin before each scan: scans would still run on drifted scanners, and index would warn after every scan.
- Accept groma's updates and drop exact scanner pins: maps would differ between machines and over time, against decision-2.
<!-- SECTION:ALTERNATIVES:END -->

