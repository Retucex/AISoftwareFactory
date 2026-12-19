---
id: TASK-167
title: Old toolkit releases can be removed safely
status: To Do
assignee: []
created_date: '2026-12-19T20:51:00Z'
labels:
  - ready-for-agent
  - build
dependencies: []
references:
  - knowledge/research/machine-wide-layout.md
priority: low
ordinal: 185000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Decision-18, point 1. Each release takes about 300 MB and nothing removes old ones: the owner's machine held five, 1.5 GB, on 2026-12-19. A command names the versions no listed workspace uses and asks before removing each. stores/ sits beside the version folders and holds people's clones, so it must never be touched. Changes requirements: promote an OpenSpec change first.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 The command lists each installed version, its size and the workspaces on this machine that name it
- [ ] #2 It asks before removing each unused version, and never offers one a listed workspace names, the running one, or anything that is not a release folder
- [ ] #3 A version that hooks or the launcher still point at is not offered
- [ ] #4 docs/user-guide.md says how to clean up
<!-- AC:END -->
