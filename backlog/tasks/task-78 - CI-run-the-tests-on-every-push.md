---
id: TASK-78
title: 'CI: run the tests on every push'
status: In Progress
assignee: []
created_date: '2026-12-15T22:51:00Z'
updated_date: '2026-12-16T16:09:53Z'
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
- [ ] #1 Every push to main runs dotnet test and node --test tools/bench on Linux, and a failure shows on the commit
- [ ] #2 macOS and Windows run the tests at least weekly and on changes under tools/factory/
- [ ] #3 docs/distribution.md §1.2 says which workflow tests what
<!-- AC:END -->
