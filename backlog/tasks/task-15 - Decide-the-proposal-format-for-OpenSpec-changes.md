---
id: TASK-15
title: Decide the proposal format for OpenSpec changes
status: Done
assignee: []
created_date: '2026-12-12T01:28:00Z'
updated_date: '2026-12-14T00:55:22Z'
labels:
  - decision
dependencies: []
documentation:
  - knowledge/research/brownfield-slice-teensypilot.md
priority: medium
ordinal: 23000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
workflow.md §2 says proposal.md uses to-spec's sections; OpenSpec's spec-driven schema expects Why, What Changes, Capabilities and Impact. Pick one shape and write it once in workflow.md (brownfield finding 3).
<!-- SECTION:DESCRIPTION:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
decision-7: proposal.md uses OpenSpec's Why / What Changes / Capabilities / Impact with to-spec's content folded in (user stories become spec requirements and scenarios; testing seams and out of scope go in Impact). Written in workflow.md §2 and §8. openspec validate --strict was checked to ignore proposal headings.
<!-- SECTION:FINAL_SUMMARY:END -->
