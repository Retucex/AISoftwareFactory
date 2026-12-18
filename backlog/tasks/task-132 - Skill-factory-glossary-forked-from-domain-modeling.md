---
id: TASK-132
title: 'Skill: /factory-glossary, forked from domain-modeling'
status: To Do
assignee: []
created_date: '2026-12-17T22:29:28Z'
updated_date: '2026-12-18T00:16:02Z'
labels:
  - build
dependencies:
  - TASK-135
documentation:
  - docs/workflow.md
priority: medium
ordinal: 150000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
decision-17: fork upstream domain-modeling so it writes the glossary and decisions where the repo's footprint puts them (decision-9's redirect, built in rather than instructed; the guard stays as a backstop).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 a fork of upstream domain-modeling with a provenance note (upstream skill, pinned commit, MIT notice)
- [ ] #2 at footprint none it writes targets/<repo>/GLOSSARY.md and Backlog.md decisions in the workspace, never repo-root GLOSSARY.md or docs/adr/
- [ ] #3 decisions go through backlog decision create; ends in factory index
- [ ] #4 the session-start hook's domain-modeling redirect line is dropped once it ships; docs/user-guide.md updated
<!-- AC:END -->
