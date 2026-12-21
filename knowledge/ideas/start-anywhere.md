---
type: idea
title: Start anywhere and see what's next across all projects
description: A session started outside any repo gets a short pointer, and factory next also covers repos at footprint full.
status: new
stage: ideation
priority: medium
tags: [sessions, hooks, next, workspace]
repos: []
---

## Problem

One install and one workspace can serve many projects, but nobody can start a session in, say, `~` and ask "what's next?" across them. Two gaps, both seen on 2026-12-21 with toolkit 0.6.0:

- **A session started outside any repo gets no context.** `factory hook session-start` finds the workspace from the folder's `origin` URL. In `~` there is none, so it prints nothing. The skills and the `factory` command still work there, but the agent is not told which workspace or repos exist.
- **`factory next` misses repos at `full`.** It reads only the workspace's own board. Repos at `none` and `specs` keep their tasks there, so they are covered. A repo at `full` has its own board and changes, which the workspace's `next` never mentions. Run inside such a repo, it fails: `factory: next: no factory.yml here or above` (tried in TeensyPilot).

## Idea

Two parts, each useful alone:

1. **A short pointer at session start.** In a folder outside any git repo, the session hook prints a few lines: the default workspace, its registered repos, and the `factory next --workspace <folder>` command. It does not print the workspace's `CLAUDE.md`, because every unrelated session started there would pay for it.
2. **`factory next` covers repos at `full`.** From the workspace, it also reads the board and changes of each registered repo at `full` that is checked out on this machine, marks each item with its repo, and names the repos it skipped for want of a checkout. `factory index` already finds these checkouts this way. Run inside a registered repo, it works instead of failing.

An unregistered repo stays as it is: the factory does nothing there.

## Why now

The owner asked on 2026-12-21 whether one global install can manage several projects, and then about starting from `~`. Only one product repo (TeensyPilot, at `full`) is registered so far, and it is one `factory next` misses. Greenfield repos are created at `full` ([conventions](../../docs/conventions.md) §2.5), so each new product widens the gap.

## Requirements

Not grilled yet. What it touches, and what to settle:

**Specs and decisions it touches**

- [hook](../../openspec/specs/hook/spec.md), "Hooks never stop unrelated work": today both hooks print nothing in a folder with no `origin`. Part 1 changes that.
- [next](../../openspec/specs/next/spec.md): it says "the board" and does not say which boards. Part 2 adds that.
- [decision-5](../../backlog/decisions/decision-5%20-%20Claude-Code-sessions-get-the-workspace-context-from-a-user-level-hook.md): the default workspace is only what `factory register` suggests, never where work lands automatically. The pointer gives it a second use, so check that it stays a pointer.
- [decision-18](../../backlog/decisions/decision-18%20-%20The-factory-keeps-one-release-folder-per-version-and-store-clones-beside-them-and-a-launcher-on-PATH-picks-the-version.md): `factory view` shows one workspace at a time because task IDs collide. Repo boards can collide in the same way, so `next` has to name the repo beside each ID.

**Open questions**

> [!question] Guess
> The pointer prints in any folder outside a git repo, not only in `~`. A git repo with no `origin` still gets nothing.

> [!question] Guess
> The pointer names only the default workspace, with one line saying how many others are listed.

> [!question] Guess
> Inside a registered repo, `factory next` shows that repo's work only: its own board at `full`, and the workspace's tasks for that repo at `none` and `specs`.

- How do ready tasks from several boards share one list: merged by priority under one `--limit`, or a group per repo?
- `next` runs at every session start and must stay fast. What may reading several boards cost, and does it need a limit?
- `next` ends with `backlog task view <id>`, which works only in the folder that holds the board. What does it print for another repo's task?
- One OpenSpec change or two? The parts touch different specs and can ship apart.

**Out of scope:** merging several workspaces into one list, and loading a repo's instructions when a session moves into it after starting elsewhere.
