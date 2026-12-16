---
id: TASK-90
title: Investigate store id clashes across workspaces
status: To Do
assignee: []
created_date: '2026-12-16T18:47:37Z'
labels:
  - decision
dependencies: []
priority: low
ordinal: 108000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
OpenSpec's store registry is machine-wide, so two workspaces can give the same id to different repos (decision-14). When doctor finds an id already registered to a clone whose origin is not the git URL in factory.yml, should that be an error or a warning, and should a workspace be able to pick a local alias for a referenced store? Investigate, then the owner decides. Until then doctor warns.
<!-- SECTION:DESCRIPTION:END -->
