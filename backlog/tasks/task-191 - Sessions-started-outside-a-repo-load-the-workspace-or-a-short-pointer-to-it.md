---
id: TASK-191
title: Sessions started outside a repo load the workspace, or a short pointer to it
status: In Progress
assignee: []
created_date: '2026-12-22T20:41:19Z'
updated_date: '2026-12-23T05:17:06Z'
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
  - openspec/changes/work-from-any-folder/specs/hook/spec.md
  - openspec/changes/work-from-any-folder/specs/notices/spec.md
  - openspec/changes/work-from-any-folder/proposal.md
priority: high
ordinal: 209000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change work-from-any-folder. A session started in the folder that holds the repos gets no rules and no notices, so its agent does not know the factory is there. There it loads the workspace in full. In any other folder outside a repo, such as the home folder, most sessions are about something else, so they get only a few lines per workspace. The hooks run at every session start on the machine and must never stop one.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 End-to-end tests cover each scenario of these requirements: in the delta spec hook, Session in a folder of repos, Pointer in any other folder and Hooks never stop unrelated work; in the delta spec notices, Session start loads notices
- [ ] #2 docs/user-guide.md §4, docs/distribution.md §5 and both adapters' READMEs say what a session gets in each kind of folder
- [ ] #3 A Claude Code session started in print mode in a folder of repos, and one in a folder with none, each name what they were given; a note records it
<!-- AC:END -->
