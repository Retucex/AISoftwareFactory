---
id: TASK-13
title: 'Research: start sessions in the product repo, not the workspace'
status: Done
assignee: []
created_date: '2026-12-12T00:53:44Z'
updated_date: '2026-12-12T02:31:27Z'
labels:
  - research
  - ready-for-agent
dependencies: []
documentation:
  - knowledge/research/brownfield-slice-teensypilot.md
  - docs/distribution.md
priority: high
ordinal: 21000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Today the Claude Code approach (distribution.md §5) has you start every session in the workspace and add the product repo with --add-dir, so the workspace CLAUDE.md loads. That is backwards from where people work. In the TeensyPilot slice the owner started in the product repo by habit, the workspace context never loaded, and skills wrote factory files into a footprint-none repo.

Question: can a session started in the product repo get the workspace context, and the right skill config, without committing anything to that repo? Compare options on footprint (adoption rule 1: local files only through .git/info/exclude), setup cost per repo and per machine, how reliably the context loads, and whether it carries over to other AI tools.

Leads to check, all unverified:
- A CLAUDE.local.md in the product repo, listed in .git/info/exclude, that imports or points at the workspace's targets/<repo>/.
- Claude Code loading CLAUDE.md from added directories (a setting or env var, if one exists), so the product repo can be the start folder and the workspace the added one.
- A user-level SessionStart hook that maps the current repo to its workspace (through each workspace's knowledge/repos/ docs) and injects the pointer.
- A factory wrapper command that starts the session from the product repo with the right flags.
- Doing nothing and checking instead: a guard that warns when a factory skill runs in a repo registered at none.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Each lead is tried hands-on and the results are recorded in a knowledge/research doc
- [x] #2 A recommendation the owner can accept as a backlog decision
- [x] #3 distribution.md §5 and TASK-5 updated to match the outcome
- [x] #4 docs/user-guide.md session-start section matches the outcome (TASK-32)
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-11: five leads tried hands-on (print mode, Claude Code 2.1.346); results and a recommendation in knowledge/research/session-start-folder.md. Recommendation: user-level SessionStart hook + additionalDirectories + PreToolUse guard, installed by TASK-8. Waiting on the owner to accept it as a decision before AC #2 and #3.

2026-12-11: owner accepted the recommendation as decision-5. distribution.md §5, the user guide and TASK-5 (now the live test of the hook, after TASK-8) updated.
<!-- SECTION:NOTES:END -->
