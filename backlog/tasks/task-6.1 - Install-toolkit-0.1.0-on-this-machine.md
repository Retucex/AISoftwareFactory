---
id: TASK-6.1
title: Install toolkit 0.1.0 on this machine
status: Done
assignee: []
created_date: '2026-12-11T16:03:06Z'
updated_date: '2026-12-11T16:03:27Z'
labels:
  - build
  - ready-for-agent
dependencies: []
documentation:
  - docs/distribution.md
parent_task_id: TASK-6
ordinal: 13000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Run tools/factory/factory install, put the release bin/ on PATH with factory env, and run factory doctor against the toolkit's own factory.yml. Note anything that fails or confuses.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 backlog, openspec and groma run from the release bin/
- [x] #2 factory doctor passes on the toolkit workspace
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Install, doctor and index passed first time (node 26.14, npm 12.2). Friction: (1) creating the phase's tasks needs backlog before the installer has run, so it had to be bootstrapped with npx backlog.md@<pin>; (2) factory env only affects the current shell, and an agent's shell does not keep env between commands, so every agent command needs the eval prefix or the release bin/ on the user's PATH in the profile.
<!-- SECTION:NOTES:END -->
