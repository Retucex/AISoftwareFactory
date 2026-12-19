---
id: TASK-167
title: Old toolkit releases can be removed safely
status: Done
assignee: []
created_date: '2026-12-19T20:51:00Z'
updated_date: '2026-12-19T21:12:22Z'
labels:
  - ready-for-agent
  - build
  - release-cleanup
dependencies: []
references:
  - knowledge/research/machine-wide-layout.md
  - groma:adaptercommand
documentation:
  - openspec/changes/archive/2026-12-19-release-cleanup/specs/releases/spec.md
modified_files:
  - tools/factory/Factory.Cli/Releases.cs
  - tools/factory/Factory.Cli/Launcher.cs
  - tools/factory/Factory.Cli/Program.cs
  - tools/factory/Factory.Cli/Commands/ReleasesCommand.cs
  - tools/factory/Factory.Cli/Commands/AdapterCommand.cs
  - tools/factory/Factory.Tests/ReleasesTests.cs
  - docs/user-guide.md
  - docs/distribution.md
priority: low
ordinal: 185000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Decision-18, point 1. Each release takes about 300 MB and nothing removes old ones: the owner's machine held five, 1.5 GB, on 2026-12-19. A command names the versions no listed workspace uses and asks before removing each. stores/ sits beside the version folders and holds people's clones, so it must never be touched. Changes requirements: promote an OpenSpec change first.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The command lists each installed version, its size and the workspaces on this machine that name it
- [x] #2 It asks before removing each unused version, and never offers one a listed workspace names, the running one, or anything that is not a release folder
- [x] #3 A version that hooks or the launcher still point at is not offered
- [x] #4 docs/user-guide.md says how to clean up
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-19: built as `factory releases [--remove]` (change release-cleanup, Linux only). Choices made while building: there is no --yes; one unreadable workspace or settings file blocks every removal, since it may name any version; the newest release is always kept; a release on the shell's PATH, or named in a workspace's CLAUDE.md, also counts as in use. Tested with stand-in releases in temporary folders, never by removing a real one. On the owner's machine the list shows 0.5.0 in use and four unused releases, 1.2 GB. Shell profiles are not read; the user guide says so.
<!-- SECTION:NOTES:END -->
