---
id: TASK-21
title: Ship docs/ and templates/ in the release folder
status: Done
assignee: []
created_date: '2026-12-12T01:28:02Z'
updated_date: '2026-12-12T02:42:11Z'
labels:
  - build
dependencies: []
documentation:
  - knowledge/research/brownfield-slice-teensypilot.md
priority: medium
ordinal: 29000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
The release folder holds only the lockfile and tools/factory, so a workspace CLAUDE.md must point at a toolkit checkout by absolute path (brownfield finding 6).
<!-- SECTION:DESCRIPTION:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-11 (with TASK-19): factory install now copies docs/, templates/ and GLOSSARY.md into <release>/toolkit/, and factory init points the workspace CLAUDE.md there instead of at a checkout. Links in the copied docs to backlog/ and knowledge/ do not resolve in the release; they are toolkit-internal. personal-factory's hand-written CLAUDE.md still points at the checkout.

2026-12-11: personal-factory's CLAUDE.md now points at the release's toolkit copy too.
<!-- SECTION:NOTES:END -->
