---
id: TASK-32
title: Write the user guide
status: Done
assignee: []
created_date: '2026-12-12T02:28:53Z'
updated_date: '2026-12-14T19:46:47Z'
labels:
  - docs
dependencies: []
priority: medium
ordinal: 40000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
docs/user-guide.md: how a person uses the factory, task by task: install the toolkit, create or adopt a workspace, register a product repo, start a session, run a flow. Written for users, not toolkit developers. Start with what works today (hand steps) and mark planned parts; each task that changes how people use the factory updates it.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 docs/user-guide.md exists, linked from README.md
- [x] #2 Covers install, workspace setup and the default workspace, repo registration, session start, and a first flow
- [x] #3 Each step says if it works today or is planned, with the task that delivers it
- [x] #4 TASK-8, TASK-13, TASK-19 and TASK-20 each have an AC to update the guide
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-11: first version of docs/user-guide.md, linked from README.md. Covers install, workspace (with default workspace and machine list as planned), registration, session start, first flow, and a today/planned table. Stays In Progress: it grows as TASK-8, 13, 19 and 20 land (each has an AC to update it). type: guide is not in the conventions registry, like type: convention for the other docs/ files; docs/ is not checked by factory index.

2026-12-11: workspace section rewritten for factory init (TASK-19).

2026-12-13: register section rewritten for factory register (TASK-20).

2026-12-13: install and session-start sections rewritten for factory adapter claude-code (TASK-8). Waits on nothing else listed in AC #4; keep it In Progress only while flows (/factory, /factory-promote) are planned.

2026-12-14: closed. Every planned step now names its task (TASK-5, 41, 43, 53, 54, 28), and each of those updates the guide when it lands (memory rule: usage-changing work updates docs/user-guide.md). TASK-53 (/factory) and TASK-54 (/factory-promote) were created for the flow skills.
<!-- SECTION:NOTES:END -->
