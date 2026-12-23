---
id: TASK-199
title: factory register --no-map leaves a repo untouched
status: Done
assignee: []
created_date: '2026-12-23T04:20:49Z'
updated_date: '2026-12-23T05:33:01Z'
labels:
  - ready-for-agent
  - build
  - easier-registration
dependencies: []
references:
  - groma:registercommand
  - groma:mapcommand
  - groma:maphealth
  - groma:indexcommand
documentation:
  - >-
    openspec/changes/archive/2026-12-23-easier-registration/specs/register/spec.md
  - openspec/changes/archive/2026-12-23-easier-registration/specs/map/spec.md
  - openspec/changes/archive/2026-12-23-easier-registration/specs/index/spec.md
  - openspec/changes/archive/2026-12-23-easier-registration/proposal.md
modified_files:
  - docs/conventions.md
  - docs/user-guide.md
  - skills/factory-register/SKILL.md
  - templates/repo.md
  - tools/factory/Factory.Cli/Commands/MapCommand.cs
  - tools/factory/Factory.Cli/Commands/RegisterCommand.cs
  - tools/factory/Factory.Cli/GromaMap.cs
  - tools/factory/Factory.Cli/MapHealth.cs
  - tools/factory/Factory.Cli/Okf/Registry.cs
  - tools/factory/Factory.Cli/Program.cs
  - tools/factory/Factory.Tests/MapTests.cs
  - tools/factory/Factory.Tests/RegisterTests.cs
  - tools/factory/Factory.Tests/RepoTestBase.cs
priority: medium
ordinal: 217000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change easier-registration. At footprint none, register still puts a .groma symlink in the repo and a line in .git/info/exclude, and a person who wants nothing at all in the folder has no way to say so. The choice is kept in the repo doc as map: none, because factory map with no repo creates every missing map. The map stays on by default: agents read less code with it.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 End-to-end tests cover each scenario of No map on request, Footprint decides where files go, Map set up and scanned, Repo registered with no map, and Map health reported
- [x] #2 The key map is in the registry of docs/conventions.md §4 and in templates/repo.md
- [x] #3 docs/user-guide.md §3 and the register skill describe --no-map, what it costs, and how to get the map later
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
`factory register --no-map` sets up no map and writes `map: none` in the repo doc. The map setup in RegisterCommand, exclude entry included, is one branch (SetUpMap), for TASK-202 to move. GromaMap.LeftOut and DropLeftOut read and remove the key. `factory map` with no repo skips and names such a repo; given the repo by name or path it sets the map up, and drops the key once the map exists, so a failed groma init keeps it. `factory index` does not warn about the missing map. Tested with YamlDotNet 18.1.2 set locally and not committed: 18.1.1 fails restore on advisory GHSA-r5w3-c3gf-w53h.
<!-- SECTION:NOTES:END -->
