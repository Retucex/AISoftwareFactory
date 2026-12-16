---
id: TASK-78
title: 'CI: run the tests on every push'
status: Done
assignee: []
created_date: '2026-12-15T22:51:00Z'
updated_date: '2026-12-16T16:28:10Z'
labels:
  - build
dependencies: []
priority: high
ordinal: 86000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Only the release workflow runs dotnet test, so release builds were broken on five platforms for three days unseen (TASK-73). Add a push workflow: dotnet test and node --test tools/bench on Linux on every push, plus macOS and Windows on a schedule or path filter to spare runner minutes. See knowledge/research/holistic-gap-review.md §3.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Every push to main runs dotnet test and node --test tools/bench on Linux, and a failure shows on the commit
- [x] #2 macOS and Windows run the tests at least weekly and on changes under tools/factory/
- [x] #3 docs/distribution.md §1.2 says which workflow tests what
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Two workflows: ci (every push, Linux x64: dotnet test, AOT publish + dotnet test with FACTORY_BIN, bench unit tests) and ci-other-os (macOS 15 and Windows 2025: dotnet test and bench tests, on pushes touching tools/factory/ and Mondays 06:17 UTC). GitHub filters paths per workflow, not per job, hence two files. The first push showed a failure as a red check on the commit (run 49842481656): Node 22's node --test takes no folder, so the workflows pass a glob. Green: ci 49844921868, ci-other-os 49844922005 (both OSes). docs/distribution.md §1.2 has a table of which workflow tests what.
<!-- SECTION:NOTES:END -->
