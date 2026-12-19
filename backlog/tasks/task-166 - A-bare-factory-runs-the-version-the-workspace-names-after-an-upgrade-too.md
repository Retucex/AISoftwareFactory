---
id: TASK-166
title: A bare factory runs the version the workspace names, after an upgrade too
status: To Do
assignee: []
created_date: '2026-12-19T20:50:58Z'
labels:
  - ready-for-agent
  - build
dependencies: []
references:
  - knowledge/research/machine-wide-layout.md
priority: medium
ordinal: 184000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Decision-18, point 2. Each shell needs an eval line naming a version, and the Claude Code hooks and workspace CLAUDE.md files hold a release's absolute path, so every upgrade leaves stale paths behind. The decision: a launcher at ~/.local/bin/factory runs the version the nearest factory.yml names, else the newest installed. It covers factory only, so it shadows no tool the person installed. Changes requirements: promote an OpenSpec change first. Linux only until TASK-41.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 With ~/.local/bin on PATH and no eval line, factory in a workspace runs the version its factory.yml names, and the newest installed one elsewhere
- [ ] #2 When the named version is not installed, the launcher says how to install it
- [ ] #3 Hooks and rendered files that named a release's path name the launcher, so upgrading the toolkit does not change them
- [ ] #4 The guess that agents' shells have ~/.local/bin on PATH is checked for Claude Code, and doctor says when it is not there
- [ ] #5 docs/user-guide.md and docs/distribution.md describe the new way to reach factory
<!-- AC:END -->
