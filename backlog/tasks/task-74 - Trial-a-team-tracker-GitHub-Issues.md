---
id: TASK-74
title: 'Trial a team tracker: GitHub Issues'
status: To Do
assignee: []
created_date: '2026-12-15T22:24:13Z'
updated_date: '2026-12-15T22:25:06Z'
labels:
  - build
dependencies: []
priority: medium
ordinal: 82000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
First tracker trial, and the one the others reuse. Register a sandbox repo whose team tracks work in GitHub Issues, write bridges/github/ (via gh), and give the skills a tracker doc for it so triage, to-tickets and implement read and close issues there while the working copy holds only ready-for-agent / ready-for-human. Bridges v1 are link only (conventions §2.6): the task holds the issue URL in references, and agents read live state through the tracker's CLI or API; nothing is synced. Read contract from knowledge/research/unified-work-view.md: given an issue URL, return its title, state and labels as JSON. Run it on a throwaway sandbox project, never a real team's tracker. Record what the bridge contract, factory register and the tracker docs had to change, so ADO and Jira start from it.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 bridges/github/ returns title, state and labels for an issue URL, and links it from a task's references
- [ ] #2 factory register can set GitHub Issues as a repo's tracker, and the skills' tracker doc for it drives create, list, label, comment and close through gh
- [ ] #3 One slice on the sandbox repo goes from an issue to a merged PR, with the issue's state owned by GitHub throughout
- [ ] #4 Findings recorded: what changed in the bridge contract, register and docs, and what ADO and Jira trials should reuse
- [ ] #5 The bridge also reads a PR URL: title, state (open, merged, closed), review state and the issues it links
- [ ] #6 The slice's PR links its issue with a closing keyword (Fixes #n), so merging closes the issue in GitHub, not the factory
<!-- AC:END -->
