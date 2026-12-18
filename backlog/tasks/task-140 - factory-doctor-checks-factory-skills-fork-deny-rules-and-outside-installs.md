---
id: TASK-140
title: factory doctor checks factory skills, fork deny rules and outside installs
status: To Do
assignee: []
created_date: '2026-12-18T00:16:01Z'
labels:
  - build
  - factory-skills
dependencies:
  - TASK-135
  - TASK-133
references:
  - groma:doctorcommand
documentation:
  - openspec/changes/factory-skills/specs/doctor/spec.md
priority: medium
ordinal: 158000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change factory-skills.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 doctor reports factory skills missing from or older than the release, once an adapter is set up
- [ ] #2 doctor reports a listed fork whose deny rule is missing, naming factory adapter claude-code as the fix
- [ ] #3 doctor reports an upstream skills plugin installed outside the factory as information only and offers no fix
- [ ] #4 end-to-end tests for each case
<!-- AC:END -->
