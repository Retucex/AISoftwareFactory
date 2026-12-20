---
id: TASK-76
title: 'Trial a team tracker: Jira'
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
ordinal: 84000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Repeat the GitHub Issues trial (TASK-74) for Jira, reusing its bridge contract and tracker-doc shape. Write its bridge as a C# class in the factory CLI (docs/bridges.md, "Adding a tool"), through the Jira Cloud REST API or a Jira CLI (pick one and pin it in the lockfile if it is a tool); issue URLs are <site>.atlassian.net/browse/<KEY>-<n>. Needs a Jira site the owner can create a sandbox project in. Bridges v1 are link only (conventions §2.6): the task holds the issue URL in references, and agents read live state through the tracker's CLI or API; nothing is synced. Read contract from knowledge/research/unified-work-view.md: given an issue URL, return its title, state and labels as JSON. Run it on a throwaway sandbox project, never a real team's tracker. Workflow transitions, not a state field, close an issue, and they differ per project: the tracker doc names how it finds the done transition. Labels map to Jira labels.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 factory issue returns title, state and labels for an issue URL, and links it from a task's references
- [ ] #2 The skills' tracker doc for Jira drives create, list, label, comment and close
- [ ] #3 One slice on the sandbox goes from an issue to a merged change, with the issue's state owned by Jira throughout
- [ ] #4 Findings recorded, including anything the bridge contract or register had to change for Jira
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
PRs: Jira hosts no code. It shows PRs from a linked code host (GitHub, Bitbucket, GitLab) in an issue's development panel, matched by the issue key in the branch, commit or PR title. The trial should check that the slice's branch and PR carry the key, and read PR state through the code host's bridge (TASK-74 for GitHub), not Jira.
<!-- SECTION:NOTES:END -->
