---
id: TASK-77
title: 'Trial a team tracker: GitLab Issues'
status: To Do
assignee: []
created_date: '2026-12-15T22:24:15Z'
updated_date: '2026-12-20T17:59:05Z'
labels:
  - build
  - ready-for-human
dependencies:
  - TASK-74
priority: low
ordinal: 85000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Repeat the GitHub Issues trial (TASK-74) for GitLab Issues, reusing its bridge contract and tracker-doc shape. Write its bridge as a C# class in the factory CLI (docs/bridges.md, "Adding a tool"), through glab; issue URLs are gitlab.com/<group>/<project>/-/issues/<n>. A free gitlab.com project is enough for the sandbox. Bridges v1 are link only (conventions §2.6): the task holds the issue URL in references, and agents read live state through the tracker's CLI or API; nothing is synced. Read contract from knowledge/research/unified-work-view.md: given an issue URL, return its title, state and labels as JSON. Run it on a throwaway sandbox project, never a real team's tracker. Scoped labels (key::value) and the open/closed state map to the factory labels.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 factory issue returns title, state and labels for an issue URL, and links it from a task's references
- [ ] #2 The skills' tracker doc for GitLab Issues drives create, list, label, comment and close
- [ ] #3 One slice on the sandbox goes from an issue to a merged change, with the issue's state owned by GitLab Issues throughout
- [ ] #4 Findings recorded, including anything the bridge contract or register had to change for GitLab Issues
- [ ] #5 The bridge also reads a merge request URL: title, state, approvals and the issues it closes
- [ ] #6 The slice's merge request closes its issue with a closing keyword (Closes #n) on merge
<!-- AC:END -->
