---
id: TASK-180
title: The launcher, factory releases and the AI tool setup work on macOS and Windows
status: To Do
assignee: []
created_date: '2026-12-21T20:21:30Z'
updated_date: '2026-12-21T20:50:25Z'
labels:
  - build
  - launcher-other-os
dependencies:
  - TASK-41
  - TASK-181
  - TASK-182
  - TASK-183
  - TASK-184
references:
  - groma:launcher
  - groma:releasescommand
documentation:
  - openspec/specs/install/spec.md
  - openspec/specs/releases/spec.md
  - openspec/changes/launcher-other-os/proposal.md
priority: low
ordinal: 198000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
The bootstrap installs the toolkit on macOS and Windows (TASK-41), but three things around it are still Linux only. The launcher (decision-18) is not written there, so each shell names a release's folder and an upgrade leaves that path and the hooks stale. `factory releases` refuses to run, so old releases stay. The adapters' hooks are not tested on Windows: the guard command uses `test`, which only a POSIX shell has, and the tests that cover the adapters skip there. Changes requirements (the install spec says the launcher is for Linux, the releases spec that the command is): promote an OpenSpec change first. launcher.sh is POSIX sh, so macOS may need only the switch; Windows needs a launcher of its own kind, still to be designed.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 On macOS and Windows, after factory install and the PATH line it prints, a bare factory runs the release the nearest factory.yml names, else the newest
- [ ] #2 factory releases lists and removes releases on macOS and Windows as the releases spec says
- [ ] #3 The hooks factory adapter claude-code and factory adapter copilot write run on Windows, checked by tests that run in ci-other-os
- [ ] #4 docs/user-guide.md and docs/distribution.md drop the Linux only notes
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Promoted to change launcher-other-os (decision-22: the Windows launcher is a copy of factory.exe). Built in slices TASK-181 to TASK-184; this task closes the change: it checks the criteria above across the slices and does the docs (#4).
<!-- SECTION:NOTES:END -->
