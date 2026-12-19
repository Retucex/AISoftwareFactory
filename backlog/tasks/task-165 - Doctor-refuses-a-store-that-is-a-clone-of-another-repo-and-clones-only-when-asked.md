---
id: TASK-165
title: >-
  Doctor refuses a store that is a clone of another repo, and clones only when
  asked
status: Done
assignee: []
created_date: '2026-12-19T20:48:59Z'
updated_date: '2026-12-19T20:51:06Z'
labels:
  - ready-for-agent
  - build
  - referenced-store-safety
dependencies: []
references:
  - groma:doctorcommand
  - knowledge/research/store-id-clashes.md
  - knowledge/research/cloning-referenced-stores.md
documentation:
  - >-
    openspec/changes/archive/2026-12-19-referenced-store-safety/specs/doctor/spec.md
modified_files:
  - docs/distribution.md
  - docs/user-guide.md
  - tools/factory/Factory.Cli/Commands/DoctorCommand.cs
  - tools/factory/Factory.Cli/Repos.cs
  - tools/factory/Factory.Tests/AdapterTests.cs
  - tools/factory/Factory.Tests/FactoryRun.cs
  - tools/factory/Factory.Tests/MachineCommandTests.cs
priority: medium
ordinal: 183000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change referenced-store-safety, and all of it (decision-19, decision-20). Someone in two workspaces whose stores share an id gets 'All good' while agents read the other organisation's specs; and doctor --yes clones with the machine's credentials though nobody agreed to it.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 An end-to-end test covers each scenario of the delta spec
- [x] #2 docs/distribution.md section 3 and docs/user-guide.md say what doctor does in each mode, and advise store ids that name the organisation
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Doctor fails on a clone of another repo, clones only on a person's yes, and --check fetches nothing. Register's URL comparison now also accepts a .git/ ending. Full suite passed (241, 85 and 310), including a yes typed in a real terminal; the clash from the research note, replayed against the published build, now fails.
<!-- SECTION:NOTES:END -->
