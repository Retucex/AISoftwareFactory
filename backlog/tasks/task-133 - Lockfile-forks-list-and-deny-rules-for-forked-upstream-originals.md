---
id: TASK-133
title: Lockfile forks list and deny rules for forked upstream originals
status: To Do
assignee: []
created_date: '2026-12-17T22:29:28Z'
updated_date: '2026-12-18T00:16:01Z'
labels:
  - build
  - factory-skills
dependencies:
  - TASK-135
references:
  - groma:adaptercommand
documentation:
  - openspec/changes/factory-skills/specs/factory-skills/spec.md
priority: medium
ordinal: 151000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
decision-17 point 3: two skills must never compete for one request. The installer and adapters need a list of forked upstream skills and must not install those. Changes install's behaviour, so it needs an OpenSpec change before it is built (CLAUDE.md rule 9).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 factory.lock.yml has a forks: list under each skills repo, read by the CLI; empty until a fork exists
- [ ] #2 factory adapter claude-code writes permissions deny Skill(<plugin>:<skill>) for each listed fork; --remove takes them out
- [ ] #3 end-to-end tests with a fixture fork entry
- [ ] #4 hands-on check in Claude Code: with the deny rule the model does not load the original; if it does, fall back to installing a filtered copy of upstream and record why
- [ ] #5 distribution §1 documents forks: and the provenance note a fork carries
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Amended 2026-12-17: the forked upstream originals are grill-with-docs, to-tickets and domain-modeling; grilling stays installed, since factory-grill calls it.

Same intent as TASK-135: goes in the factory-skills change (knowledge/ideas/factory-skills.md).

Promoted 2026-12-17: slice of change factory-skills; deny rules chosen over a filtered copy (skillOverrides does not affect marketplace plugins).
<!-- SECTION:NOTES:END -->
