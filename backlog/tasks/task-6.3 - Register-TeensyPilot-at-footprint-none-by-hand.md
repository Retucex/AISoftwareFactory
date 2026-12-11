---
id: TASK-6.3
title: Register TeensyPilot at footprint none by hand
status: Done
assignee: []
created_date: '2026-12-11T16:03:07Z'
updated_date: '2026-12-11T21:36:16Z'
labels:
  - build
  - ready-for-agent
dependencies:
  - TASK-6.2
documentation:
  - docs/conventions.md
parent_task_id: TASK-6
ordinal: 15000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
No factory-register skill yet. Write knowledge/repos/teensypilot.md (footprint none), create targets/TeensyPilot/ as an OpenSpec store listed in factory.yml, write targets/TeensyPilot/agents/ (tracker doc from templates/agents/issue-tracker-backlog.md, triage labels, domain), and GLOSSARY.md. Nothing is added to the TeensyPilot repo except entries in .git/info/exclude.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 factory doctor registers the TeensyPilot store
- [x] #2 git status in TeensyPilot shows no new files
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Hand steps, as input for factory-register: (1) openspec store setup <id> --path <ws>/targets/<id> --no-init-git (it also registers; doctor's register path was checked by unregistering, then factory doctor --yes registered it again); (2) add the store to factory.yml; (3) knowledge/repos/<id>.md from templates/repo.md; (4) targets/<id>/agents/: issue-tracker.md from the toolkit template (sed the placeholders, drop the comment), triage-labels.md copied from the upstream setup skill, domain.md written by hand to point at the workspace glossary, decisions and store; (5) targets/<id>/GLOSSARY.md; (6) .groma in the repo's .git/info/exclude. Friction: conventions say targets/<repo>/ but not whether <repo> is the repo name (TeensyPilot) or the repos doc name (teensypilot); used the kebab-case doc name everywhere. There is no domain.md template for footprint none. Backlog.md decisions have no labels, so the repo goes in a title prefix (a guess). The repo has local-only work (untracked pilot2.0/, local branch 2.0) that the factory must not touch.
<!-- SECTION:NOTES:END -->
