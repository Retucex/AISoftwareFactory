---
id: TASK-187
title: factory next, notices, links, index and view work in any folder outside a repo
status: Done
assignee: []
created_date: '2026-12-22T20:41:16Z'
updated_date: '2026-12-23T05:32:59Z'
labels:
  - ready-for-agent
  - build
  - work-from-any-folder
dependencies: []
references:
  - groma:workspace
  - groma:repos
  - groma:machine
  - groma:nextcommand
  - groma:noticescommand
  - groma:linkscommand
  - groma:indexcommand
  - groma:viewcommand
documentation:
  - >-
    openspec/changes/archive/2026-12-23-work-from-any-folder/specs/workspace-lookup/spec.md
  - openspec/changes/archive/2026-12-23-work-from-any-folder/specs/next/spec.md
  - openspec/changes/archive/2026-12-23-work-from-any-folder/proposal.md
modified_files:
  - docs/distribution.md
  - docs/user-guide.md
  - tools/factory/Factory.Cli/Commands/IndexCommand.cs
  - tools/factory/Factory.Cli/Commands/LinksCommand.cs
  - tools/factory/Factory.Cli/Commands/NextCommand.cs
  - tools/factory/Factory.Cli/Commands/NoticesCommand.cs
  - tools/factory/Factory.Cli/Commands/ViewCommand.cs
  - tools/factory/Factory.Cli/Machine.cs
  - tools/factory/Factory.Cli/Paths.cs
  - tools/factory/Factory.Cli/Repos.cs
  - tools/factory/Factory.Cli/Workspace.cs
  - tools/factory/Factory.Tests/IndexCommandTests.cs
  - tools/factory/Factory.Tests/NoticesTests.cs
  - tools/factory/Factory.Tests/WorkspaceLookupTests.cs
priority: high
ordinal: 205000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change work-from-any-folder. In the folder that holds a person's repos, factory notices, links, index and view fail with 'no factory.yml here or above'; only next falls back, and always to the default workspace, even where the repos below belong to another. One lookup, used by all five, resolves the folder (decision-23). The machine's checkout list can hold entries of workspaces no longer listed and of folders since deleted; those do not count. The lookup runs at session start in a later slice, so it reads only the machine's lists and the repo docs.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 End-to-end tests cover each scenario of the delta spec workspace-lookup and of Next outside any repo in the delta spec next, with a home folder set for the test
- [x] #2 In a workspace, a registered repo and an unregistered repo, the five commands do what they did before
- [x] #3 docs/user-guide.md says which workspace each command uses outside a repo, and docs/distribution.md §5 no longer says work never lands in the default workspace
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
One lookup, Workspace.Locate(command, given, cwd), serves next, notices, links, index and view. Workspace.Outside(dir) is its part for a folder in no repo and no workspace: it starts no program, so the session hooks can call it. Repos.Below(dir) and Repos.Recorded() give the recorded checkouts that count: of a listed workspace that has the repo's doc, in a folder that still is a git checkout. Being in a git repo is also checked by files (Repos.InGit), so in a bare repo, or one git refuses to read, no command writes to another workspace; next used to show the default workspace there.
<!-- SECTION:NOTES:END -->
