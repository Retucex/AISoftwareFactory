---
id: TASK-202
title: >-
  Registering a repo and moving it share one description of what each footprint
  holds
status: Done
assignee: []
created_date: '2026-12-23T04:56:30Z'
updated_date: '2026-12-23T20:55:46Z'
labels:
  - ready-for-agent
  - build
  - move-footprint
dependencies:
  - TASK-199
references:
  - groma:registercommand
  - groma:refreshcommand
  - groma:gromamap
documentation:
  - >-
    openspec/changes/archive/2026-12-23-move-footprint/specs/footprint-move/spec.md
  - openspec/changes/archive/2026-12-23-move-footprint/proposal.md
modified_files:
  - tools/factory/Factory.Cli/FootprintLayout.cs
  - tools/factory/Factory.Cli/Commands/RegisterCommand.cs
  - tools/factory/Factory.Cli/Rendered.cs
  - tools/factory/Factory.Tests/FootprintLayoutTests.cs
  - >-
    groma/systems/aisoftwarefactory/containers/factory/components/footprintlayout.md
priority: medium
ordinal: 220000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change move-footprint: groundwork, no behaviour changes. What each footprint holds, and where, is spelled out inside factory register: its branches for none, specs and full, the skills docs, the repo doc text, the store entry and the map. A move needs the same knowledge in both directions, and a second copy would drift. It waits for TASK-199, which changes the same code for --no-map.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The existing tests of factory register and factory refresh pass with their expected output unchanged
- [x] #2 For a repo and a footprint, one place in the code gives the files the factory writes there with their text, and register and refresh use it
- [x] #3 A unit test covers what it gives for each of none, specs and full, and for a repo with a team tracker
- [x] #4 The groma map has any new file (factory map .)
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
FootprintLayout (a RegisteredRepo and a footprint) gives the glossary, the skills docs and the repo doc with their text, and the store entry and the folders of the specs, board and map. Register writes from it; refresh reaches it through Rendered.All, so RefreshCommand.cs needed no change. A move builds two layouts of one repo and compares Files(); RegisteredRepo.OfDoc reads the repo back from its repo doc. At full, ask for AgentDocs() or Files() once backlog/ exists: the tracker doc has that board's task prefix. A present repo doc is the owner's, so a move changes its keys and the Whereabouts sentence rather than replacing it. Register and refresh gave the same output and files, byte for byte, before and after this change, in 8 cases (each footprint, --no-map, a team tracker, two refusals).
<!-- SECTION:NOTES:END -->
