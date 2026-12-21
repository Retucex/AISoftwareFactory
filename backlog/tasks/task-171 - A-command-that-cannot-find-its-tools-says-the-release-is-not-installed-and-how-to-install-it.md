---
id: TASK-171
title: >-
  A command that cannot find its tools says the release is not installed and how
  to install it
status: Done
assignee: []
created_date: '2026-12-20T18:54:03Z'
updated_date: '2026-12-21T02:49:09Z'
labels:
  - ready-for-agent
  - bug
  - cli
  - missing-release-advice
dependencies: []
references:
  - groma:linkcheck
  - groma:envcommand
  - groma:workloader
documentation:
  - >-
    openspec/changes/archive/2026-12-20-missing-release-advice/specs/install/spec.md
modified_files:
  - tools/factory/Factory.Cli/Backlog/LinkCheck.cs
  - tools/factory/Factory.Cli/Commands/EnvCommand.cs
  - tools/factory/Factory.Cli/Commands/RelinkCommand.cs
  - tools/factory/Factory.Cli/Commands/ViewCommand.cs
  - tools/factory/Factory.Cli/Work/ItemContent.cs
  - tools/factory/Factory.Cli/Work/WorkLoader.cs
  - tools/factory/Factory.Tests/MissingReleaseTests.cs
  - tools/factory/Factory.Tests/LinkCheckTests.cs
  - tools/factory/Factory.Tests/MachineCommandTests.cs
  - docs/user-guide.md
priority: medium
ordinal: 189000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
In a checkout whose toolkit version is not installed (a version bump on main, or a new machine), `factory view` and `factory links` stop with: backlog is not on PATH (run eval "$(factory env)"). That advice cannot work. The commands already look on PATH and then in the running toolkit's release folder, so they reach this message only when the tool is in neither place, and factory env then puts a folder that does not exist on PATH, with exit code 0 and no warning. Where factory was never installed there is also no bare factory to run.

Found on 2026-12-20: release 0.4.0 was installed, the checkout was at 0.5.0, and running `tools/factory/factory install` was the whole fix. With the release installed, factory needs no eval line; only a person typing backlog, openspec or groma does.

The same text is in view, links, relink and index, for backlog and for openspec. doctor already names the right fix, with the running binary's own path. The launcher already stops on a missing release; the checkout's shim does not go through it.

To reproduce without touching the machine's releases: run `tools/factory/factory links TASK-166` with FACTORY_HOME set to an empty folder, from a shell that has not run factory env.

Changes requirements (commands' output, and factory env's exit code): promote an OpenSpec change first.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 With the toolkit's release not installed and backlog not on PATH, factory view, links and relink fail with a message that names the missing version and an install command that works as printed, also where no bare factory is on PATH
- [x] #2 factory index gives the same advice in its warnings for backlog and openspec, and still finishes its other checks
- [x] #3 factory env fails with that message on stderr and prints nothing on stdout when the release folder is missing; its output with the release installed is unchanged
- [x] #4 When the release is installed but one tool is missing from it, the message names that tool and the command that repairs it
- [x] #5 With the release installed, factory links works in a shell that has not run factory env, and a test covers it
- [x] #6 Tests cover the missing release for view, links, relink, index and env
- [x] #7 docs/user-guide.md says that factory needs no eval line, and what to run when the release is not installed
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-20: change missing-release-advice promoted and built. LinkCheck.Missing names the missing version (or the tool missing from an installed release) and the toolkit's own install command by full path; view, links, relink fail with it, index warns and finishes; env fails with empty stdout. Tests in MissingReleaseTests. view itself needs a sized terminal no test has, so its message is covered through WorkLoader.Load, which links shares. dotnet test: 725 passed.
<!-- SECTION:NOTES:END -->
