---
type: idea
title: Tasks, docs and decisions that belong to no repo
description: A task can be global, said with a label; one that names neither a repo nor global is reported.
status: promoted
stage: requirements
priority: medium
change: global-work
tags: [workspace, tasks, docs]
repos: []
---

## Problem

Some work belongs to no product repo. A task with no repo label looks the same whether that was meant or the label was forgotten: it is listed in the workspace and mentioned in no repo.

## Idea

Every item belongs to one or more registered repos or to none (**global**), and a task says which.

## Why now

The owner asked for it on 2026-12-22. [The repo switch in the view](view-repo-switch.md) needs its rules.

## Requirements

Settled by grilling on 2026-12-22, as part of [work-from-any-folder](work-from-any-folder.md), and split out when that one was promoted.

1. A task is **global** only with the label `global`, which `factory index` knows and `factory register` refuses as a repo name. It does not combine with a repo label.
2. A task may carry several repo labels, and then shows under each.
3. An open task with neither is **unassigned**: `factory index` warns, never failing `--check`, and only on the board of a workspace with a registered repo. A repo's own board at `full` is exempt, since its tasks are that repo's.
4. A doc is global when its `repos` list is empty, as notices already work. Accepted cost: a doc with a forgotten repo looks global.
5. A decision belongs to the repo its title starts with (`<repo>: ...`, as the domain docs ask at `none` and `specs`), else it is global. Accepted cost: a mistyped prefix looks global.
6. A global change lives in the workspace's own `openspec/`. In a personal workspace, which has none, `/factory-promote` creates it when the first one is needed.
7. `factory work` on a global task gives the workspace and the notices that apply everywhere.
8. In a repo, the count at the end of `factory next` also covers ready global tasks.

### Living requirements it changes

- [index](../../openspec/specs/index/spec.md): "Labels and changes agree", and a new one for unassigned tasks.
- [register](../../openspec/specs/register/spec.md): "Repo name".
- [next](../../openspec/specs/next/spec.md): the count of ready tasks elsewhere, which `work-from-any-folder` adds.
- [factory-skills](../../openspec/specs/factory-skills/spec.md): new, `/factory-promote` creating `openspec/`.
- `work`, the spec `work-from-any-folder` adds: "Several repos or none".

### Decisions it rests on

- No decision is recorded: each choice is cheap to reverse.

### Out of scope

- Loading global tasks' context in a session in a repo.
