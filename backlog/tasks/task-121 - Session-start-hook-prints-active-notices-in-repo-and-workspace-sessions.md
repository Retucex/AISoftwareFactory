---
id: TASK-121
title: Session-start hook prints active notices in repo and workspace sessions
status: Done
assignee: []
created_date: '2026-12-17T22:18:04Z'
updated_date: '2026-12-18T05:58:23Z'
labels:
  - build
  - notices
dependencies:
  - TASK-120
references:
  - groma:hookcommand
  - groma:adaptercommand
  - groma:noticescommand
documentation:
  - openspec/changes/archive/2026-12-18-notices/specs/notices/spec.md
priority: medium
ordinal: 139000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change notices. The SessionStart hook prints nothing in the workspace today; it should print the factory notices output there and after the workspace context in a registered repo.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 in a session started inside a listed workspace the hook prints the notices output
- [x] #2 in an unregistered repo it prints nothing; on any error the session goes on; inactive notices are never printed
- [x] #3 end-to-end tests for the three places; docs/distribution.md §5 describes the output
- [x] #4 in a registered repo a SessionStart hook of its own prints the notices output, beside the workspace context, so a long context cannot cut it off
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-18: built as factory hook notices, a second SessionStart hook the adapter installs: Claude Code caps each hook's output at 10,000 characters and shows a 2,000-character preview past it. The owner confirmed that workspace sessions get every active notice, labelled. Not tried in a live session: that needs a release and factory adapter claude-code run again (TASK-125 AC 3 checks it).
<!-- SECTION:NOTES:END -->
