---
id: TASK-5
title: 'Live test: the session hook in an interactive Claude Code session'
status: To Do
assignee: []
created_date: '2026-12-11T01:36:32Z'
updated_date: '2026-12-19T20:33:35Z'
labels:
  - research
  - ready-for-human
dependencies:
  - TASK-8
documentation:
  - docs/distribution.md
ordinal: 5000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Check decision-5 live once TASK-8 installs it: in an interactive session started in a registered product repo (footprint none), the SessionStart hook's workspace context loads, it comes back after /clear and compaction, the guard refuses a factory file, and a repo nobody has registered sees no hook output. The old question (does the workspace CLAUDE.md load when the product repo is an added directory) was answered by TASK-13: the start folder's CLAUDE.md loads, an added directory's does not.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Hook context loads in an interactive session started in a registered product repo
- [ ] #2 Context comes back after /clear and after compaction
- [ ] #3 Guard refuses a factory file in a repo at footprint none
- [ ] #4 A repo nobody has registered gets no hook output
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-11: live evidence from TASK-6.7: a session started in ~/source/repos/personal-factory with --add-dir ~/source/repos/TeensyPilot loaded the workspace context, used factory env and wrote nothing into TeensyPilot across three /implement runs. Still wait for TASK-13 before closing.

2026-12-19: needs a person. An agent drove an interactive session in a throwaway repo; Claude Code 2.1.353 stopped at 'Trust this folder?' (default No), which is the person's to answer, so no hook ran. The 0.5.0 hooks are installed at user level on this machine. Recipe, about five minutes: make a workspace folder with factory.yml, a CLAUDE.md holding a codeword and knowledge/repos/app.md (type: repo, resource: https://example.com/acme/app.git, footprint: none); list its path in <dir>/factory/workspaces; make git repos app and other with origin git@example.com:acme/<name>.git. Run 'XDG_CONFIG_HOME=<dir> claude' in app and trust it: ask for the codeword, again after /clear, again after /compact, then ask it to write docs/adr/0001-x.md (the guard must refuse). In other, ask for the codeword: it must not know it.
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
author: Claude
created: 2026-12-12T00:53:44Z

---

Depends on the outcome of TASK-13: if sessions start in the product repo, this test changes or is moot.

---
<!-- COMMENTS:END -->
