---
id: TASK-135
title: >-
  Ship the factory's own skills in the release and install them through the
  adapter
status: To Do
assignee: []
created_date: '2026-12-17T23:42:22Z'
updated_date: '2026-12-17T23:49:53Z'
labels:
  - build
dependencies: []
references:
  - knowledge/ideas/factory-skills.md
documentation:
  - docs/distribution.md
priority: medium
ordinal: 153000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
No factory skill exists yet, and nothing packages one: the release carries only the pinned upstream skill repos, and the Claude Code adapter installs those as plugin marketplaces. Every Skill: task (TASK-54 to TASK-60, 126, 127, 132) and the retrospectives change's /factory-retro need this. Changes install and adapter behaviour, so it needs an OpenSpec change before it is built (CLAUDE.md rule 9); TASK-133 (leave out forked originals) belongs in the same change.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 an OpenSpec change is promoted and this task carries its label before it is built
- [ ] #2 factory skills live in one folder of this repo as SKILL.md files named factory-<verb> (distribution §6)
- [ ] #3 the release carries them and factory adapter claude-code installs them; --remove takes them out
- [ ] #4 factory doctor reports a missing or stale factory skill
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Idea: knowledge/ideas/factory-skills.md (grill, then promote as change factory-skills).
<!-- SECTION:NOTES:END -->
