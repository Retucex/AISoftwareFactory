---
id: TASK-191
title: Sessions started outside a repo load the workspace, or a short pointer to it
status: Done
assignee: []
created_date: '2026-12-22T20:41:19Z'
updated_date: '2026-12-23T05:33:00Z'
labels:
  - ready-for-agent
  - build
  - work-from-any-folder
dependencies:
  - TASK-186
  - TASK-187
  - TASK-190
references:
  - groma:hookcommand
  - groma:noticescommand
  - groma:repos
documentation:
  - openspec/changes/archive/2026-12-23-work-from-any-folder/specs/hook/spec.md
  - >-
    openspec/changes/archive/2026-12-23-work-from-any-folder/specs/notices/spec.md
  - openspec/changes/archive/2026-12-23-work-from-any-folder/proposal.md
modified_files:
  - adapters/claude-code/README.md
  - adapters/copilot/README.md
  - docs/distribution.md
  - docs/user-guide.md
  - tools/factory/Factory.Cli/Commands/HookCommand.cs
  - tools/factory/Factory.Cli/Commands/NoticesCommand.cs
  - tools/factory/Factory.Tests/AdapterTests.cs
  - tools/factory/Factory.Tests/CopilotAdapterTests.cs
  - tools/factory/Factory.Tests/WorkspaceLookupTests.cs
priority: high
ordinal: 209000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change work-from-any-folder. A session started in the folder that holds the repos gets no rules and no notices, so its agent does not know the factory is there. There it loads the workspace in full. In any other folder outside a repo, such as the home folder, most sessions are about something else, so they get only a few lines per workspace. The hooks run at every session start on the machine and must never stop one.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 End-to-end tests cover each scenario of these requirements: in the delta spec hook, Session in a folder of repos, Pointer in any other folder and Hooks never stop unrelated work; in the delta spec notices, Session start loads notices
- [x] #2 docs/user-guide.md §4, docs/distribution.md §5 and both adapters' READMEs say what a session gets in each kind of folder
- [x] #3 A Claude Code session started in print mode in a folder of repos, and one in a folder with none, each name what they were given; a note records it
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Outside a repo both session hooks ask Workspace.Outside: repos below the folder load that workspace in full (instructions within the 10,000 limit, all active notices); any other folder gets the pointer from session-start and nothing from notices. The pointer leaves out a listed workspace that is gone. Any error now ends a hook with exit 0, also a line of the checkout list that is no path. In a folder of a workspace this machine does not list, session-start stays silent, as the workspace lookup does.

Criterion 3, Claude Code print mode (claude -p, Haiku, no tools, scratch settings pointing at the AOT build, scratch machine lists), 2026-12-23. In a folder of repos it named the workspace's path, the canary word of its CLAUDE.md and that of the notice labelled for the repo shop. In a folder with none it named the workspace's path, the repo shop, factory work <task>, factory notices, factory next --workspace <folder>, and what to read first; it said there was no canary word and no notice.
<!-- SECTION:NOTES:END -->
