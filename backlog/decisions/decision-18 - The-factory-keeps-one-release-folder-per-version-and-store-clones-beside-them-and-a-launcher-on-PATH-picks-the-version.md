---
updated_date: '2026-12-21T20:49:37Z'
id: decision-18
title: >-
  The factory keeps one release folder per version and store clones beside them,
  and a launcher on PATH picks the version
date: '2026-12-19T20:48:21Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
Decision-14 placed store clones in a machine-wide folder and left the rest of the machine's layout open: where pinned tools live, how factory reaches PATH, and what factory view shows with several workspaces. Each release takes about 300 MB and nothing removes old ones. Each shell needs an eval line naming a version, and the Claude Code hooks and workspace CLAUDE.md files hold a release's absolute path, which changes at every upgrade.

### Related

- TASK-89: the decision task
- knowledge/research/machine-wide-layout.md: the options compared
- decision-14: the stores folder, kept
- change:factory-launcher: builds point 2
- change:release-cleanup: builds the clean-up command of point 1
- change:launcher-other-os: points 1 and 2 on macOS and Windows
- decision-22: the launcher on Windows
- TASK-166: the launcher
- TASK-167: removing old releases
- TASK-168: the workspace switcher
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
1. Pinned tools keep one folder per toolkit version. A clean-up command names the versions no listed workspace uses and asks before removing each.
2. A stable launcher, ~/.local/bin/factory, runs the version the nearest factory.yml names, else the newest installed. It covers factory only; backlog, openspec and groma still come from factory env.
3. Store clones stay in stores/<id> under the factory data folder, as decision-14 says.
4. factory view shows one workspace at a time, with a key to switch between the workspaces on this machine, built once someone uses two daily.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
No existing install breaks: version folders and factory env keep working. Hooks and rendered files can name the launcher, so an upgrade no longer changes their paths. The clean-up must match version names only, since stores/ sits beside them. Whether agents' shells have ~/.local/bin on PATH is a guess to check when the launcher is built.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
One current version: breaks workspaces on other versions. A shared store per tool version: rebuilds part of npm. Launchers for every tool: shadow tools the person installed. direnv: one more tool to require. Clones in a folder the person picks, or beside each workspace: one more setting, or several clones for an id OpenSpec registers once. All workspaces merged in the view: task ids collide.
<!-- SECTION:ALTERNATIVES:END -->

