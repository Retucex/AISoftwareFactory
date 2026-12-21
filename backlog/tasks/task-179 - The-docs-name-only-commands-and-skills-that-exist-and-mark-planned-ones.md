---
id: TASK-179
title: The docs name only commands and skills that exist, and mark planned ones
status: Done
assignee: []
created_date: '2026-12-21T20:15:37Z'
updated_date: '2026-12-21T20:16:13Z'
labels:
  - ready-for-agent
  - docs
dependencies: []
modified_files:
  - README.md
  - docs/conventions.md
  - docs/distribution.md
  - docs/user-guide.md
  - docs/workflow.md
  - factory.lock.yml
ordinal: 197000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Fast lane: docs only, no requirement changes. A docs review on 2026-12-21 found text that sends a reader the wrong way: distribution.md says doctor installs a new version's pins (it stops) and lists factory upgrade and factory footprint, which do not exist; workflow.md shows /factory-footprint as usable; the README and user guide list finished tasks as planned; conventions 5.1 and the lockfile's comment are out of date; the user guide does not say what factory next does.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 distribution.md §4 and §6 agree with what doctor does and with factory help
- [x] #2 workflow.md marks /factory-footprint as planned (TASK-81), and no doc lists a Done task as planned
- [x] #3 The user guide says what factory next shows, with its --label and --limit options
- [x] #4 factory index --check passes
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-21: checked against factory help, DoctorCommand, MapElements, the bootstrap and release scripts, and the board. dotnet test: 739 passed; factory index --check and the relative links pass.
<!-- SECTION:NOTES:END -->
