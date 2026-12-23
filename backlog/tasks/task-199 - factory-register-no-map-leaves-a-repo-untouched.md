---
id: TASK-199
title: factory register --no-map leaves a repo untouched
status: In Progress
assignee: []
created_date: '2026-12-23T04:20:49Z'
updated_date: '2026-12-23T04:59:30Z'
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
  - openspec/changes/easier-registration/specs/register/spec.md
  - openspec/changes/easier-registration/specs/map/spec.md
  - openspec/changes/easier-registration/specs/index/spec.md
  - openspec/changes/easier-registration/proposal.md
priority: medium
ordinal: 217000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change easier-registration. At footprint none, register still puts a .groma symlink in the repo and a line in .git/info/exclude, and a person who wants nothing at all in the folder has no way to say so. The choice is kept in the repo doc as map: none, because factory map with no repo creates every missing map. The map stays on by default: agents read less code with it.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 End-to-end tests cover each scenario of No map on request, Footprint decides where files go, Map set up and scanned, Repo registered with no map, and Map health reported
- [ ] #2 The key map is in the registry of docs/conventions.md §4 and in templates/repo.md
- [ ] #3 docs/user-guide.md §3 and the register skill describe --no-map, what it costs, and how to get the map later
<!-- AC:END -->
