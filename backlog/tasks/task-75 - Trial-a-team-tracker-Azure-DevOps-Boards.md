---
id: TASK-75
title: 'Trial a team tracker: Azure DevOps Boards'
status: To Do
assignee: []
created_date: '2026-12-15T22:24:14Z'
updated_date: '2026-12-20T17:59:05Z'
labels:
  - build
  - ready-for-human
dependencies:
  - TASK-74
priority: low
ordinal: 83000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Repeat the GitHub Issues trial (TASK-74) for Azure DevOps Boards, reusing its bridge contract and tracker-doc shape. Write its bridge as a C# class in the factory CLI (docs/bridges.md, "Adding a tool"), through az boards (azure-devops CLI extension); work item URLs are dev.azure.com/<org>/<project>/_workitems/edit/<n>. Needs an Azure DevOps organization the owner can create a sandbox project in. Bridges v1 are link only (conventions §2.6): the task holds the issue URL in references, and agents read live state through the tracker's CLI or API; nothing is synced. Read contract from knowledge/research/unified-work-view.md: given an issue URL, return its title, state and labels as JSON. Run it on a throwaway sandbox project, never a real team's tracker. States are per-process (Agile, Scrum, Basic) and tags stand in for labels: map ready-for-agent / ready-for-human to tags and say how close maps to each process's done state.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 factory issue returns title, state and labels for an issue URL, and links it from a task's references
- [ ] #2 The skills' tracker doc for Azure DevOps Boards drives create, list, label, comment and close
- [ ] #3 One slice on the sandbox goes from an issue to a merged change, with the issue's state owned by Azure DevOps Boards throughout
- [ ] #4 Findings recorded, including anything the bridge contract or register had to change for Azure DevOps Boards
- [ ] #5 The bridge also reads an Azure Repos PR URL: title, state, reviewer votes and linked work items
- [ ] #6 The slice's PR links its work item (AB#n or the PR's work-item link), and completing it moves the item to the process's done state
<!-- AC:END -->
