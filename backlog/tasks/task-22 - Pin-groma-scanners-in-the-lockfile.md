---
id: TASK-22
title: Pin groma scanners in the lockfile
status: Done
assignee: []
created_date: '2026-12-12T01:28:03Z'
updated_date: '2026-12-14T01:13:28Z'
labels:
  - build
dependencies: []
documentation:
  - knowledge/research/brownfield-slice-teensypilot.md
priority: low
ordinal: 30000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
groma scan made an empty map because no scanner was installed, and the agent could not install @groma/scanner-csharp because the lockfile does not pin it (brownfield finding 7). Pin the scanners the toolkit supports; note that .ino files are seen by none.
<!-- SECTION:DESCRIPTION:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
factory.lock.yml gains a scanners section: all 25 official @groma/scanner-* packages at their latest versions (2026-12-13), each checked compatible with groma 0.8.0 via its groma.scanner.discovery.compatibility, with groma's available/experimental status. distribution.md §1 says to add them with 'groma plugin add <npm>@<version>' from the lockfile (groma caches them; factory install does not), how to bump them with groma, and that no scanner reads .ino; workflow.md §8 points factory-register at it. Checked: groma plugin add @groma/scanner-csharp@0.2.3 then scan on a scratch C# repo created 2 elements and recorded the pin in config.json. doctor and the 149 tests pass.
<!-- SECTION:FINAL_SUMMARY:END -->
