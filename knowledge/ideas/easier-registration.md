---
type: idea
title: Register many repos, repos with no origin, and leave no trace
description: Register a folder of repos at once, recognise repos with no origin, and skip the map to leave a repo untouched.
status: promoted
stage: requirements
priority: medium
change: easier-registration
tags: [register, footprint, workspace]
repos: []
---

## Problem

Registration is one repo at a time. A repo with no `origin` registers, then is not recognised: `next` calls it unregistered, and the hooks and the guard ignore it. A repo at `none` still gets a `.groma` symlink and an exclude line, because groma accepts no map outside the repo ([TASK-7](../../backlog/tasks/task-7%20-%20Ask-groma-upstream-for-an-outside-repo-bundle-path.md)).

## Idea

`factory register` takes a folder of repos, matches a repo with no `origin` by its checkout, and can leave out the map.

## Why now

The owner keeps many repos in one folder and wants nothing added to them (2026-12-22).

## Requirements

Settled by grilling on 2026-12-22, as part of [work-from-any-folder](work-from-any-folder.md), and split out when that one was promoted.

1. A repo with no `origin` is matched by its recorded checkout path, worktrees included, by the hooks, the guard and every command. Moving the folder breaks the match, and the message names the command that records the new path.
2. `factory index` warns when a repo registered without a URL has since gained an `origin`.
3. `factory register --all <folder>` finds the git repos below the folder that no workspace registers and shows a checklist with nothing ticked, since such a folder also holds other people's projects. With no terminal it only lists them; `--yes` registers them all. All are registered at `none`.
4. `--no-map` leaves the product repo untouched: no `.groma` link and no exclude line, and so no map. The default keeps the map: agents read less code with it, and git never shows the link.
5. A repo that has moved is recorded again with `factory register <path> --name <repo>`, which on a registered repo records the path and changes nothing else (the owner, 2026-12-22). `factory map` was ruled out: it would create the map `--no-map` left out.

### Living requirements it changes

- [register](../../openspec/specs/register/spec.md): "Footprint decides where files go", "Nothing overwritten", "Map set up and scanned", and new ones for `--all` and `--no-map`.
- [hook](../../openspec/specs/hook/spec.md): "Session start prints the workspace context", "Guard refuses new factory files" and "Hooks never stop unrelated work".
- [map](../../openspec/specs/map/spec.md): "Repo found by name or checkout", and a new one for repos registered with no map.
- [index](../../openspec/specs/index/spec.md): new, a repo that has gained an `origin`.

### Decisions it rests on

- [decision-23](../../backlog/decisions/decision-23%20-%20Outside-any-repo-a-command-or-session-works-in-the-workspace-its-folder-resolves-to-and-may-write-there.md), point 4: a repo with no `origin` is matched by its recorded checkout.
- [decision-3](../../backlog/decisions/decision-3%20-%20Zero-footprint-in-repos-whose-team-has-not-opted-in.md) holds.

### Out of scope

- A map folder outside the repo, which waits on groma ([TASK-7](../../backlog/tasks/task-7%20-%20Ask-groma-upstream-for-an-outside-repo-bundle-path.md)).
- Moving a repo from `full` back to `none` ([TASK-81](../../backlog/tasks/task-81%20-%20factory-footprint-gets-the-team-agreement-then-moves-a-repo.md)).
