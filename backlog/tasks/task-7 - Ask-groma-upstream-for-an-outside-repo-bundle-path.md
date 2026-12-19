---
id: TASK-7
title: Ask groma upstream for an outside-repo bundle path
status: To Do
assignee: []
created_date: '2026-12-11T01:36:33Z'
updated_date: '2026-12-19T20:35:49Z'
labels:
  - ready-for-human
dependencies: []
references:
  - knowledge/questions/groma-map-outside-the-repo.md
documentation:
  - knowledge/research/tool-hands-on-checks.md
ordinal: 7000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
groma 0.8.0 only accepts groma/ or .groma/ inside the repo, and init writes AGENTS.md. Ask upstream for a path option and an opt-out. Publishing outside the repo, so the owner sends it.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A draft issue in the repo asks for a bundle path outside the repo and a way to stop init writing AGENTS.md, with the groma version and steps to reproduce
- [ ] #2 The owner has sent it, and the task links the issue
- [ ] #3 knowledge/research/tool-hands-on-checks.md links the issue and names the workaround it would retire
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-19: the drafts are ready to send, reproduced with groma 0.8.0 where they show output. Draft: knowledge/questions/groma-map-outside-the-repo.md. The hands-on note links the draft; change that to the issue once sent.
<!-- SECTION:NOTES:END -->
