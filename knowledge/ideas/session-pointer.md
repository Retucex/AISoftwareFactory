---
type: idea
title: A pointer to the workspaces in sessions started outside any repo
description: A session started in ~ or another folder outside git gets a few lines naming the workspaces and their repos.
status: promoted
stage: requirements
priority: medium
change: work-from-any-folder
tags: [sessions, hooks, workspace]
repos: []
---

## Problem

`factory hook session-start` finds the workspace from the folder's `origin` URL. In `~` there is none, so it prints nothing (tried on 2026-12-21 with toolkit 0.6.0). The skills and the `factory` command still work there, but the agent is not told which workspaces or repos exist, or where their rules are.

## Idea

In a folder outside any git repo, the session hook prints a few lines that point at the workspaces, without loading their instructions.

## Why now

The owner asked on 2026-12-21 about starting sessions from `~`. It pairs with [start-anywhere.md](start-anywhere.md), which makes `factory next` cover every registered repo and is built first.

## Requirements

> [!note] Narrowed on 2026-12-22
> The owner chose to load the workspace in full in a folder with registered repos below it, such as `~/source/repos`, though never in `~` itself. The pointer covers every other folder outside a repo, so items 1 and 4 below hold only there. See [work-from-any-folder](work-from-any-folder.md), part A; promote the two as one change.

Settled by grilling on 2026-12-21, as part of [start-anywhere.md](start-anywhere.md), and split out when that one was promoted.

1. **Where.** The `session-start` hook prints the pointer in any folder outside a git repo, not only `~`. It still prints nothing in an unregistered repo, in a repo with no `origin`, in a folder inside a listed workspace, and on a machine with no workspace listed.
2. **What.** For every listed workspace, one line with its folder and its registered repos, and the `factory next --workspace <folder>` command. Naming only the default workspace would give a partial answer that looks complete.
3. **Before work.** One more line: before working in one of these repos, read its workspace's `CLAUDE.md` and its repo doc, and run `factory notices` there. The hook runs only at session start, so a session that moves into a repo later would never see the rules.
4. **No full text.** It prints neither a workspace's `CLAUDE.md` nor its notices, since most sessions started there are about something else.

It also updates the [user guide](../../docs/user-guide.md) §4 and [distribution](../../docs/distribution.md) §5.

### Living requirements it changes

- [hook](../../openspec/specs/hook/spec.md): "Hooks never stop unrelated work", which has both hooks print nothing in a folder with no `origin`.
- [notices](../../openspec/specs/notices/spec.md): none. The notices hook stays as it is.

### Decisions it rests on

- [decision-5](../../backlog/decisions/decision-5%20-%20Claude-Code-sessions-get-the-workspace-context-from-a-user-level-hook.md) holds: the pointer only informs, and no work lands in the default workspace automatically.
- No new decision is recorded: each choice here is cheap to reverse.

### Out of scope

- Loading a repo's instructions automatically when a session moves into it.
