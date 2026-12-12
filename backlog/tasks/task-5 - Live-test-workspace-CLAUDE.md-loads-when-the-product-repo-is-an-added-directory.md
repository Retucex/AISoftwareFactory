---
id: TASK-5
title: >-
  Live test: workspace CLAUDE.md loads when the product repo is an added
  directory
status: To Do
assignee: []
created_date: '2026-12-11T01:36:32Z'
updated_date: '2026-12-12T01:39:53Z'
labels:
  - research
  - ready-for-agent
dependencies:
  - TASK-13
documentation:
  - docs/distribution.md
ordinal: 5000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Verify the Claude Code adapter approach in docs/distribution.md §5 in a throwaway workspace and product repo.
<!-- SECTION:DESCRIPTION:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-11: live evidence from TASK-6.7: a session started in ~/source/repos/personal-factory with --add-dir ~/source/repos/TeensyPilot loaded the workspace context, used factory env and wrote nothing into TeensyPilot across three /implement runs. Still wait for TASK-13 before closing.
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
author: Claude
created: 2026-12-12T00:53:44Z

---

Depends on the outcome of TASK-13: if sessions start in the product repo, this test changes or is moot.

---
<!-- COMMENTS:END -->
