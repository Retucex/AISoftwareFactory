---
id: TASK-135
title: Factory skills folder, install copy and Claude Code adapter registration
status: Done
assignee: []
created_date: '2026-12-17T23:42:22Z'
updated_date: '2026-12-19T20:27:09Z'
labels:
  - build
  - factory-skills
dependencies: []
references:
  - groma:installcommand
documentation:
  - >-
    openspec/changes/archive/2026-12-17-factory-skills/specs/factory-skills/spec.md
  - openspec/changes/archive/2026-12-17-factory-skills/specs/install/spec.md
priority: medium
ordinal: 153000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
No factory skill exists yet, and nothing packages one: the release carries only the pinned upstream skill repos, and the Claude Code adapter installs those as plugin marketplaces. Every Skill: task (TASK-54 to TASK-60, 126, 127, 132) and the retrospectives change's /factory-retro need this. Changes install and adapter behaviour, so it needs an OpenSpec change before it is built (CLAUDE.md rule 9); TASK-133 (leave out forked originals) belongs in the same change.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 skills/ at the root is a marketplace with one plugin, factory; manifests labelled Claude Code specific; claude plugin validate passes
- [x] #2 factory install copies skills/ into the release's toolkit/skills/, with no lockfile pin
- [x] #3 factory adapter claude-code registers it as a directory marketplace and enables the factory plugin; --remove takes both out and keeps other settings
- [x] #4 end-to-end tests with a fixture skill factory-hello (in the tests, not shipped)
- [x] #5 hands-on check in Claude Code: /factory:factory-hello works; whether bare /factory-hello works is recorded, and docs use the long form if not
- [x] #6 this repo's CLAUDE.md says how to try a checkout's skills (claude --plugin-dir, /reload-plugins); distribution §5 and §6, adapters/claude-code/README.md, docs/user-guide.md updated
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Idea: knowledge/ideas/factory-skills.md (grill, then promote as change factory-skills).

Promoted 2026-12-17 as change factory-skills (knowledge/ideas/factory-skills.md); this task is its first slice.

Built 2026-12-17. skills/ uses source "./" and plugin.json skills: "./" (like mattpocock-skills), so a skill is skills/factory-<verb>/SKILL.md and the checkout is tried with claude --plugin-dir skills (not skills/<plugin>). Marketplace and plugin are both named factory: settings key factory@factory. plugin.json has no version on purpose: the skills carry the toolkit's version and the marketplace path changes per release. Hands-on (Claude Code 2.1.352, claude -p --plugin-dir with a fixture factory-hello): both /factory:factory-hello and bare /factory-hello ran the skill.
<!-- SECTION:NOTES:END -->
