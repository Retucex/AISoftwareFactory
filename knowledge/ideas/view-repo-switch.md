---
type: idea
title: Switch between repos in factory view
description: factory view shows all work, global work or one repo's, and every list follows the choice.
status: promoted
stage: requirements
priority: medium
change: view-repo-switch
tags: [view, workspace]
repos: []
---

## Problem

`factory view` shows the whole workspace and has no notion of a current repo; `label:` filters tasks only. It never reads the board or changes of a repo at `specs` or `full` from its checkout, so those are missing.

## Idea

A key picks All, Global or one repo, and every list follows.

## Why now

The owner asked for it on 2026-12-22. It is built after [global work](global-work.md), whose rules say what belongs to no repo.

## Requirements

Settled by grilling on 2026-12-22, as part of [work-from-any-folder](work-from-any-folder.md), and split out when that one was promoted.

1. The view shows All, Global or one registered repo. The top bar always names which, and every list and count follows it.
2. `R` opens a list of the choices with their open-task counts; `[` and `]` step through them.
3. It opens on the repo the person is in, else on All. `--repo <name>` picks another.
4. With a repo chosen, it shows that repo's items, plus notices that apply everywhere, since they are in force there. Other global items are one key away. Unassigned tasks show only in All.
5. Repos at `specs` and `full` are read from their recorded checkouts, and watched, as the workspace is. Items of another board are marked with their repo, since IDs collide, and an update runs in the folder of its own board.
6. Status, label and sort choices stay when the repo changes. Following a link to an item the choice hides switches to its repo, and `Backspace` switches back.
7. `g` opens the chosen repo's map when no item says otherwise.
8. `factory view` runs inside a registered repo, where it fails today.

### Living requirements it changes

- [view](../../openspec/specs/view/spec.md): "Same join as links", "Updates through the tools", "Live and parallel work", "Hand-off to groma's map", and new ones for the switch.

### Decisions it rests on

- [decision-18](../../backlog/decisions/decision-18%20-%20The-factory-keeps-one-release-folder-per-version-and-store-clones-beside-them-and-a-launcher-on-PATH-picks-the-version.md) holds: workspaces are not merged. This switches repos inside one workspace.

### Out of scope

- Switching workspaces, which stays [TASK-168](../../backlog/tasks/task-168%20-%20factory-view-switches-between-this-machines-workspaces.md).
