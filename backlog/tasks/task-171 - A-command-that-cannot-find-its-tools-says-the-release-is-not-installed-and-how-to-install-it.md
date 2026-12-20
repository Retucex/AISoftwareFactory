---
id: TASK-171
title: >-
  A command that cannot find its tools says the release is not installed and how
  to install it
status: To Do
assignee: []
created_date: '2026-12-20T18:54:03Z'
labels:
  - ready-for-agent
  - bug
  - cli
dependencies: []
references:
  - groma:linkcheck
  - groma:envcommand
  - groma:workloader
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
- [ ] #1 With the toolkit's release not installed and backlog not on PATH, factory view, links and relink fail with a message that names the missing version and an install command that works as printed, also where no bare factory is on PATH
- [ ] #2 factory index gives the same advice in its warnings for backlog and openspec, and still finishes its other checks
- [ ] #3 factory env fails with that message on stderr and prints nothing on stdout when the release folder is missing; its output with the release installed is unchanged
- [ ] #4 When the release is installed but one tool is missing from it, the message names that tool and the command that repairs it
- [ ] #5 With the release installed, factory links works in a shell that has not run factory env, and a test covers it
- [ ] #6 Tests cover the missing release for view, links, relink, index and env
- [ ] #7 docs/user-guide.md says that factory needs no eval line, and what to run when the release is not installed
<!-- AC:END -->
