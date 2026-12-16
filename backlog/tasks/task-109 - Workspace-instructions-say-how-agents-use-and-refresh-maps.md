---
id: TASK-109
title: Workspace instructions say how agents use and refresh maps
status: Done
assignee: []
created_date: '2026-12-16T21:29:44Z'
updated_date: '2026-12-16T22:28:12Z'
labels:
  - build
  - docs
  - groma-maps
dependencies:
  - TASK-107
documentation:
  - openspec/changes/groma-maps/specs/init/spec.md
priority: medium
ordinal: 127000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice 4 of change groma-maps. templates/workspace/CLAUDE.md (and this repo's CLAUDE.md where it applies): query a repo's architecture with groma view <id> --plain before reading its code wholesale; name touched elements as groma: references; link changed elements from design.md; run factory map <repo> after a slice that changes the repo's structure merges. Agent-facing text follows conventions §7.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Template text added and init's test checks it
- [x] #2 factory refresh brings it to an existing workspace (checked on personal-factory)
- [x] #3 workflow.md says when a map is refreshed
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
templates/workspace/CLAUDE.md gains rule 14 (read a repo's groma map before its code with groma view --plain in the map's folder; name touched elements as groma:<repo>/<element-id> refs; link changed elements from design.md; run factory map <repo> after a structural slice merges) and lists groma among the pinned tools; written to conventions §7 (positive, one rule, no restated environment). init's test (MachineCommandTests) asserts it. factory refresh --check on personal-factory showed CLAUDE.md behind with no local edits, and refresh brought the rule in (left uncommitted there for the owner). workflow.md §2 step 5 says when to run factory map. This repo's CLAUDE.md is unchanged: it registers no repos, and its own map is TASK-111.
<!-- SECTION:FINAL_SUMMARY:END -->
