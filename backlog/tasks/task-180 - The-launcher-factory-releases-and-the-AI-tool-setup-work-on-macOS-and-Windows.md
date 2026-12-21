---
id: TASK-180
title: The launcher, factory releases and the AI tool setup work on macOS and Windows
status: Done
assignee: []
created_date: '2026-12-21T20:21:30Z'
updated_date: '2026-12-21T21:42:14Z'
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
  - openspec/changes/archive/2026-12-21-launcher-other-os/proposal.md
modified_files:
  - docs/user-guide.md
  - docs/distribution.md
priority: low
ordinal: 198000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
The bootstrap installs the toolkit on macOS and Windows (TASK-41), but three things around it are still Linux only. The launcher (decision-18) is not written there, so each shell names a release's folder and an upgrade leaves that path and the hooks stale. `factory releases` refuses to run, so old releases stay. The adapters' hooks are not tested on Windows: the guard command uses `test`, which only a POSIX shell has, and the tests that cover the adapters skip there. Changes requirements (the install spec says the launcher is for Linux, the releases spec that the command is): promote an OpenSpec change first. launcher.sh is POSIX sh, so macOS may need only the switch; Windows needs a launcher of its own kind, still to be designed.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 On macOS and Windows, after factory install and the PATH line it prints, a bare factory runs the release the nearest factory.yml names, else the newest
- [x] #2 factory releases lists and removes releases on macOS and Windows as the releases spec says
- [x] #3 The hooks factory adapter claude-code and factory adapter copilot write run on Windows, checked by tests that run in ci-other-os
- [x] #4 docs/user-guide.md and docs/distribution.md drop the Linux only notes
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Promoted to change launcher-other-os (decision-22: the Windows launcher is a copy of factory.exe). Built in slices TASK-181 to TASK-184; this task closes the change: it checks the criteria above across the slices and does the docs (#4).

Released as v0.7.0 (release run 50904397735, all six platforms). Bootstrap run 50905304842 installed it on osx-arm64 (after a rerun for an npm network error), osx-x64 and win-x64: install wrote the launcher and a bare factory version printed 0.7.0 on each, so #1 is now checked by a real install too.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Built as change launcher-other-os (decision-22) in TASK-181 to TASK-184; docs/user-guide.md and docs/distribution.md drop the Linux only notes. #1 is checked by tests on each OS (launcher.sh under macOS sh; the AOT factory.exe copied to the launcher path on Windows), not yet by a real install there: the published 0.6.0 has Linux binaries only, so the bootstrap workflow's new bare-factory step warns until the next release, then checks it.
<!-- SECTION:FINAL_SUMMARY:END -->
