---
type: idea
title: Work on any registered repo, or on none, from any folder
description: Sessions, tasks and factory view follow the repo being worked on, not the start folder; some work has no repo.
status: exploring
stage: requirements
priority: high
tags: [sessions, hooks, workspace, view, footprint]
repos: []
---

## Problem

The owner wants the factory fully apart from the product repos: one folder of many repos, a session started anywhere, and work on a task of any of them, with every task, change and notice kept outside them. At footprint `none` the storage is already there. The context is not: it follows the folder a session starts in, not the work.

Tried on 2026-12-22 with this repo's `main` build (after 0.7.0), a fresh config, one workspace and three throwaway repos at `none`:

1. **Outside a repo, a session gets nothing.** In the parent folder of the repos, the session hooks print no workspace rules and no notices. `factory notices`, `links` and `index` fail there; only `factory next` falls back to the default workspace.
2. **Context does not follow a switch of repo.** A session started in `shop` has `shop`'s notices. When it takes a task of `api`, nothing loads `api`'s.
3. **A task does not lead to its code.** `factory next` shows a task's repo label but not the checkout, which only `~/.config/factory/checkouts` holds.
4. **Work with no repo is indistinguishable from a forgotten label.** A task with no repo label is listed in the workspace and is not mentioned in any repo. Nothing says whether that was meant.
5. **`factory view` has no notion of a current repo.** It shows the whole workspace; `label:` filters tasks only. It never reads the board or changes of a repo at `specs` or `full` from its checkout, so those are missing.
6. **A repo with no `origin` registers, then is not recognised.** `next` calls it unregistered, and the hooks and the guard ignore it.
7. **The product repo still gets a `.groma` symlink** and a line in `.git/info/exclude`, because groma accepts no map outside the repo ([TASK-7](../../backlog/tasks/task-7%20-%20Ask-groma-upstream-for-an-outside-repo-bundle-path.md)).
8. **Registration is one repo at a time.**

## Idea

Every item belongs either to one or more registered repos or to none (**global**), and the person or agent picks which of these they are working in. The folder they are in only sets the first choice.

- **Sessions:** started in a folder that holds registered repos, they load the default workspace; elsewhere outside a repo, they get a short pointer to it.
- **Tasks:** one command starts a task from any folder and gives the context of its repo.
- **Global work:** tasks and docs can say they belong to no repo.
- **View:** `factory view` switches between all, global and each repo, and every list follows.
- **Registration:** a folder of repos at once, with or without `origin`, and with no trace in them when the person wants none.

## Why now

The owner asked for it on 2026-12-22. [start-anywhere](start-anywhere.md) has just made `factory next` cover every registered repo, so finding work across repos is solved and starting it is the next gap.

## Requirements

Settled by the owner on 2026-12-22: the goal above, global tasks and docs with a required `global` label on tasks, the repo switch in the view, and what loads outside a repo (A1, A2). The other details below are proposals, not yet grilled.

> [!question] Guess
> Every numbered detail below, unless marked as the owner's, is Claude's proposal.

### A. Sessions outside a repo

1. **In a folder that holds registered repos, load the workspace** (owner). In a folder outside any git repo with a registered repo's checkout in it, such as `~/source/repos`, the session hooks give the workspace's instructions and its active notices, those with `repos` labelled.
2. **In any other folder outside a repo, print the short pointer** (owner), such as in `~`: the few lines [session-pointer](session-pointer.md) settled, with no instructions and no notices.
3. **"Holds" means directly inside.** Counting checkouts at any depth would make `~` load everything, which the owner ruled out. Repos grouped in subfolders (`~/source/repos/acme/shop`) load from `acme`, not from `repos`.
4. **Which workspace:** the one that registers the repos in the folder. When several do, the default workspace if it is one of them, else the first listed; the others are named.
5. **List the registered repos** with the instructions, each with its footprint and checkout.
6. **Keep within the output limit.** Claude Code cuts each hook's output at 10,000 characters (per the comment in `HookCommand.cs`), and the workspace `CLAUDE.md` template alone is 9,736 bytes. The repo list needs a hook of its own, or the template must shrink.
7. **Same fallback in every command** that needs a workspace (`notices`, `links`, `index`, `view`): the default workspace, named in the output, in any folder outside a repo. Commands that write say where they wrote.
8. **An unregistered repo stays as it is:** nothing loads there.

### B. Starting a task

1. **`factory work <task>`** (name open) prints, from any folder: the repo and its checkout, where its specs, glossary and skills' config are, the notices that apply, and the folder to run `backlog` in.
2. **It only reads.** Setting the status stays with `backlog task edit`.
3. **A global task** gives the workspace and the global notices. A task of several repos gives each repo's context.
4. **No checkout on this machine:** it says so and how to record one.
5. The workspace `CLAUDE.md` and the `/factory` skill tell agents to run it before work on a task, also when they change repo in one session.

### C. Global tasks and docs

1. **A task** is global only when it has the label `global` (owner); `factory register` refuses that name for a repo. A task with neither that label nor a repo's is **unassigned**, and `factory index` warns about it.
2. **A doc** is global when its `repos` list is empty, which is already how notices work. No new key.
3. **In a repo,** `factory next` lists only that repo's work, as now, and ends with a count of ready global tasks.
4. **A global change** lives in the workspace's own `openspec/`. A personal workspace has none today, so its global tasks take the fast lane until it does.
5. `global` goes in the [glossary](../../GLOSSARY.md) once settled.

### D. Switching repo in `factory view`

1. **A repo switch** (owner): a key opens a list of All, Global and each registered repo, with counts of open tasks. The top bar always names the current one.
2. **Every list follows it** (owner): tasks, changes, specs, docs and notices, and the counts. `g` opens that repo's map.
3. **First choice:** inside a registered repo, that repo; elsewhere, All.
4. **In a repo,** notices that apply everywhere show too, since they are in force there. Other global items do not.
5. **Status, label and sort choices** stay when the repo changes. Following a link to an item of another repo switches to it, and `Backspace` switches back.
6. **Repos at `specs` and `full`** are read from their checkouts, as `factory next` does. Each item of another board is marked with its repo, since IDs collide, and an update runs in the folder of its own board.

### E. Registration

1. **No `origin`:** match the repo by its recorded checkout, worktrees included. A clone elsewhere is not recognised until it is registered or recorded.
2. **`factory register --all <folder>`** lists the git repos directly in the folder that no workspace registers, asks which to add, and registers them at `none`.
3. **`--no-map`** leaves the product repo untouched: no `.groma`, no exclude line. The repo then has no architecture map.

### Open questions

1. **Does a decision have a repo?** Backlog.md decisions have no labels, so the view cannot sort them by repo. Options: show them all in every choice, or derive the repo from their Related links. Claude recommends showing them all first.
2. **Should a session in a repo load global tasks' context?** Proposed no: a count only.

### Relation to session-pointer

[session-pointer](session-pointer.md), grilled on 2026-12-21, settled a short pointer for every folder outside a repo, since most sessions started there are about something else. The owner narrowed it on 2026-12-22: it now covers the folders A1 does not. Both change the same hook, so promote them as one change.

### Living requirements it changes

- [hook](../../openspec/specs/hook/spec.md): "Session start prints the workspace context" and "Hooks never stop unrelated work".
- [notices](../../openspec/specs/notices/spec.md): "Session start loads notices".
- [next](../../openspec/specs/next/spec.md): "Next in a registered repo" and "Next in an unregistered repo".
- [view](../../openspec/specs/view/spec.md): "Same join as links", "Live and parallel work", "Hand-off to groma's map", and new requirements for the switch.
- [register](../../openspec/specs/register/spec.md): "Repo name" and "Map set up and scanned", and new ones for `--all` and `--no-map`.
- A new spec for `factory work`.

### Decisions it touches

- [decision-5](../../backlog/decisions/decision-5%20-%20Claude-Code-sessions-get-the-workspace-context-from-a-user-level-hook.md): it makes the default workspace only a suggestion, never where work lands automatically. A1 and A7 change that, so they need a decision that amends it. Its matching by `origin` alone also changes (E1).
- [decision-18](../../backlog/decisions/decision-18%20-%20The-factory-keeps-one-release-folder-per-version-and-store-clones-beside-them-and-a-launcher-on-PATH-picks-the-version.md) holds: workspaces are not merged. D switches repos inside one workspace; switching workspaces stays [TASK-168](../../backlog/tasks/task-168%20-%20factory-view-switches-between-this-machines-workspaces.md).
- [decision-3](../../backlog/decisions/decision-3%20-%20Zero-footprint-in-repos-whose-team-has-not-opted-in.md) holds.

### Size

Too much for one change. Suggested changes, in order: A with B and session-pointer (sessions and starting a task), C (global work), D (the view, which needs C), E (registration, independent).

### Out of scope

- Merging several workspaces into one list or view.
- Moving a repo that is at `full` back to `none` ([TASK-81](../../backlog/tasks/task-81%20-%20Skill-factory-footprint-move-a-repo-between-footprints.md)).
- A map folder outside the repo, which waits on groma (TASK-7).
