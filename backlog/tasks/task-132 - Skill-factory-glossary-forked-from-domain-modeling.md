---
id: TASK-132
title: 'Skill: /factory-glossary, forked from domain-modeling'
status: Done
assignee: []
created_date: '2026-12-17T22:29:28Z'
updated_date: '2026-12-18T04:25:05Z'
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
- [x] #1 a fork of upstream domain-modeling with a provenance note (upstream skill, pinned commit, MIT notice)
- [x] #2 at footprint none it writes targets/<repo>/GLOSSARY.md and Backlog.md decisions in the workspace, never repo-root GLOSSARY.md or docs/adr/
- [x] #3 decisions go through backlog decision create; ends in factory index
- [x] #4 the session-start hook's domain-modeling redirect line is dropped once it ships; docs/user-guide.md updated
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
skills/factory-glossary forks domain-modeling: a footprint table says where the glossary and decisions go, decisions go through backlog decision create, and it ends in factory index. Model-invocable, since factory-grill calls it. The session-start hook's domain-modeling line and the workspace template's copy are gone. Smoke run at footprint none, started in the product repo: terms went to targets/shop/GLOSSARY.md and the repo stayed clean; the session's permissions blocked backlog decision create, so that command was checked by hand in the same kind of fixture.
<!-- SECTION:FINAL_SUMMARY:END -->
