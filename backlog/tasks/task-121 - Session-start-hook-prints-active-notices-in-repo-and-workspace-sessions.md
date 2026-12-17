---
id: TASK-121
title: Session-start hook prints active notices in repo and workspace sessions
status: To Do
assignee: []
created_date: '2026-12-17T22:18:04Z'
labels:
  - build
  - notices
dependencies:
  - TASK-120
references:
  - groma:hookcommand
documentation:
  - openspec/changes/notices/specs/notices/spec.md
priority: medium
ordinal: 139000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change notices. The SessionStart hook prints nothing in the workspace today; it should print the factory notices output there and after the workspace context in a registered repo.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 in a registered repo the hook prints the notices output after the workspace context
- [ ] #2 in a session started inside a listed workspace the hook prints the notices output
- [ ] #3 in an unregistered repo it prints nothing; on any error the session goes on; inactive notices are never printed
- [ ] #4 end-to-end tests for the three places; docs/distribution.md §5 describes the output
<!-- AC:END -->
