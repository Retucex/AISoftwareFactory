---
id: TASK-116
title: domain.md at full sends decisions to the repo's Backlog.md board
status: Done
assignee: []
created_date: '2026-12-17T19:44:41Z'
updated_date: '2026-12-19T20:24:08Z'
labels:
  - build
  - docs
  - domain-doc-decisions
dependencies: []
documentation:
  - knowledge/research/onboarding-slice-teensypilot.md
  - >-
    openspec/changes/archive/2026-12-19-domain-doc-decisions/specs/register/spec.md
modified_files:
  - templates/agents/domain-full.md
  - templates/agents/domain-specs.md
  - tools/factory/Factory.Cli/Commands/RegisterCommand.cs
  - tools/factory/Factory.Tests/RegisterTests.cs
ordinal: 134000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
templates/agents/domain-repo.md says decisions live in docs/adr/; at full they are Backlog.md decisions on the repo's board (onboarding finding 4). With footprint specs, they stay in the workspace, so the template may need a full and a specs variant.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 At full, the rendered domain.md names `backlog decision list --plain` for reading decisions and sends new ones to the repo's board
- [x] #2 At full, the rendered domain.md doesn't mention docs/adr/
- [x] #3 At specs, the rendered domain.md sends new decisions to the workspace's board
- [x] #4 Register end-to-end tests check both footprints
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Change domain-doc-decisions: one domain template per footprint (none, specs, full).
<!-- SECTION:NOTES:END -->
