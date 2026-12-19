---
id: TASK-140
title: factory doctor checks factory skills, fork deny rules and outside installs
status: Done
assignee: []
created_date: '2026-12-18T00:16:01Z'
updated_date: '2026-12-19T20:27:09Z'
labels:
  - build
  - factory-skills
dependencies:
  - TASK-135
  - TASK-133
references:
  - groma:doctorcommand
documentation:
  - openspec/changes/archive/2026-12-17-factory-skills/specs/doctor/spec.md
priority: medium
ordinal: 158000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change factory-skills.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 doctor reports factory skills missing from or older than the release, once an adapter is set up
- [x] #2 doctor reports a listed fork whose deny rule is missing, naming factory adapter claude-code as the fix
- [x] #3 doctor reports an upstream skills plugin installed outside the factory as information only and offers no fix
- [x] #4 end-to-end tests for each case
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Built 2026-12-17. The checks live in AdapterCommand.Check (one place knows the settings), called by doctor; they run only when the adapter's hooks or the factory marketplace are in the user settings. 'Older than the release' is read as: registered from another release's toolkit/skills. Outside installs come from enabledPlugins and plugins/installed_plugins.json, shown as a new 'info' line. Tests now drop CLAUDE_CONFIG_DIR so doctor never reads the developer's settings. On this machine doctor now fails until 'factory install' re-copies the toolkit (0.2.1 was installed before skills/ existed).
<!-- SECTION:NOTES:END -->
