---
id: TASK-135
title: Factory skills folder, install copy and Claude Code adapter registration
status: To Do
assignee: []
created_date: '2026-12-17T23:42:22Z'
updated_date: '2026-12-18T00:16:01Z'
labels:
  - build
  - factory-skills
dependencies: []
references:
  - groma:installcommand
documentation:
  - openspec/changes/factory-skills/specs/factory-skills/spec.md
  - openspec/changes/factory-skills/specs/install/spec.md
priority: medium
ordinal: 153000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
No factory skill exists yet, and nothing packages one: the release carries only the pinned upstream skill repos, and the Claude Code adapter installs those as plugin marketplaces. Every Skill: task (TASK-54 to TASK-60, 126, 127, 132) and the retrospectives change's /factory-retro need this. Changes install and adapter behaviour, so it needs an OpenSpec change before it is built (CLAUDE.md rule 9); TASK-133 (leave out forked originals) belongs in the same change.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 skills/ at the root is a marketplace with one plugin, factory; manifests labelled Claude Code specific; claude plugin validate passes
- [ ] #2 factory install copies skills/ into the release's toolkit/skills/, with no lockfile pin
- [ ] #3 factory adapter claude-code registers it as a directory marketplace and enables the factory plugin; --remove takes both out and keeps other settings
- [ ] #4 end-to-end tests with a fixture skill factory-hello (in the tests, not shipped)
- [ ] #5 hands-on check in Claude Code: /factory:factory-hello works; whether bare /factory-hello works is recorded, and docs use the long form if not
- [ ] #6 this repo's CLAUDE.md says how to try a checkout's skills (claude --plugin-dir, /reload-plugins); distribution §5 and §6, adapters/claude-code/README.md, docs/user-guide.md updated
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Idea: knowledge/ideas/factory-skills.md (grill, then promote as change factory-skills).

Promoted 2026-12-17 as change factory-skills (knowledge/ideas/factory-skills.md); this task is its first slice.
<!-- SECTION:NOTES:END -->
