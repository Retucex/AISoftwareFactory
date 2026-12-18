---
id: TASK-137
title: factory index checks retrospective follow-ups
status: Done
assignee: []
created_date: '2026-12-17T23:42:23Z'
updated_date: '2026-12-18T05:13:40Z'
labels:
  - build
  - retrospectives
dependencies:
  - TASK-136
references:
  - groma:indexcommand
documentation:
  - openspec/changes/archive/2026-12-18-retrospectives/specs/index/spec.md
priority: medium
ordinal: 155000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change retrospectives. Nothing lost: every finding has a follow-up that exists.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 index fails on a finding with no F<n> follow-up, naming the retrospective and the finding
- [x] #2 index fails on a follow-up task or decision ID that names nothing, reusing the Related-entry resolution
- [x] #3 index warns, never failing --check, when an open retrospective is settled; whether its tasks are Done does not matter
- [x] #4 end-to-end tests for each case; docs/conventions.md describes the checks
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Okf/Retrospective.cs reads the Findings table and Follow-ups. A missing or malformed follow-up is a doc problem (index.md is not rebuilt); an ID that names nothing fails index with or without --check, through DecisionLinks.Exists; a settled open one warns. Rules in conventions §4.2.
<!-- SECTION:FINAL_SUMMARY:END -->
