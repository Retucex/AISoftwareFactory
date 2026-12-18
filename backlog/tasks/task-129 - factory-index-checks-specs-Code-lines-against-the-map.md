---
id: TASK-129
title: 'factory index checks specs'' Code: lines against the map'
status: To Do
assignee: []
created_date: '2026-12-17T22:24:53Z'
updated_date: '2026-12-18T05:02:21Z'
labels:
  - build
dependencies: []
references:
  - groma:indexcommand
  - knowledge/retros/2026-12-17-notices-session.md
priority: medium
ordinal: 147000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
The links and view specs' Code: lines name groma:workgraph and groma:workloader, which are not on the toolkit's map; nothing reports it. Changes index's behaviour, so it needs an OpenSpec change before it is built (CLAUDE.md rule 9). Retrospective: knowledge/retros/2026-12-17-notices-session.md.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 an OpenSpec change is promoted and this task carries its label before it is built
- [ ] #2 index warns when a spec's Code: line names an element the map does not hold
<!-- AC:END -->
