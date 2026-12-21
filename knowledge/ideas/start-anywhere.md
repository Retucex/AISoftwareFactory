---
type: idea
title: Start anywhere and see what's next across all product repos
description: A session started outside any repo gets a short pointer, and factory next also covers repos at footprint full.
status: exploring
stage: requirements
priority: medium
tags: [sessions, hooks, next, workspace]
repos: []
---

## Problem

One install and one workspace can serve many product repos, but nobody can start a session in, say, `~` and ask "what's next?" across them. Two gaps, both seen on 2026-12-21 with toolkit 0.6.0:

- **A session started outside any repo gets no context.** `factory hook session-start` finds the workspace from the folder's `origin` URL. In `~` there is none, so it prints nothing. The skills and the `factory` command still work there, but the agent is not told which workspace or repos exist.
- **`factory next` misses repos at `full`.** It reads only the workspace's own board. Repos at `none` and `specs` keep their tasks there, so their tasks are covered. A repo at `full` has its own board, which the workspace's `next` never mentions. It also misses the OpenSpec changes of repos at `specs` and `full`, which live in the repo. Run inside such a repo, it fails: `factory: next: no factory.yml here or above` (tried in TeensyPilot), although the workspace instructions loaded there say to resume with it.

## Idea

The starting point; Requirements has what was settled. Two parts, each useful alone:

1. **A short pointer at session start.** In a folder outside any git repo, the session hook prints a few lines: the default workspace, its registered repos, and the `factory next --workspace <folder>` command. It does not print the workspace's `CLAUDE.md`, because every unrelated session started there would pay for it.
2. **`factory next` covers repos at `full`.** From the workspace, it also reads the board and changes of each registered repo at `full` that is checked out on this machine, marks each item with its repo, and names the repos it skipped for want of a checkout. `factory index` already finds these checkouts this way. Run inside a registered repo, it works instead of failing.

An unregistered repo stays as it is: the factory does nothing there.

## Why now

The owner asked on 2026-12-21 whether one global install can manage several product repos, and then about starting from `~`. Only one product repo (TeensyPilot, at `full`) is registered so far, and it is one `factory next` misses. Greenfield repos are created at `full` ([conventions](../../docs/conventions.md) §2.5), so each new product widens the gap.

## Requirements

Settled by grilling on 2026-12-21. Two OpenSpec changes, `factory next` first: it fixes something broken today, and the pointer is a convenience.

### Change 1: `factory next` covers every registered repo

1. **One list in the workspace.** It holds the workspace's board and the board of each registered repo at `full`: all work in progress first, then all ready tasks by priority, each marked with its repo. One list gives one answer to "what's next?". Accepted cost: priorities set in different repos are ranked against each other.
2. **Changes too.** Changes ready to archive and changes with no slices also come from the checkouts of repos at `specs` and `full`, each marked with its repo.
3. **One limit.** `--limit` (default 5) caps the ready tasks in total. When some are hidden, a ready count per repo shows where the rest are.
4. **Opening a task.** Task lines stay short. The output ends with one line per board shown, giving its repo and folder, since `backlog task view <id>` works only in the folder that holds the board.
5. **Nothing hides the rest.** A repo at `specs` or `full` with no checkout recorded on this machine is named as skipped, with the `factory map <path>` command that records it. One whose board cannot be read is named too. Both leave the exit code at 0, as in `factory index`.
6. **In a registered repo**, `next` shows that repo's work only, wherever its board lives: its own board at `full`, the workspace's tasks labelled with its name at `none` and `specs`.
7. **`--label <repo>`** selects all of that repo's work, also at `full`, where tasks do not carry the repo's label. Any other label stays literal.
8. **Which copy of a board.** Inside a repo, the checkout the person is in, worktrees included. From the workspace, the checkout recorded on this machine. Other branches are not combined; `factory view` shows those.
9. **Outside any workspace or repo**, a bare `next` uses the default workspace and says so. In an unregistered repo it fails and names `factory register`.

It also updates the `/factory` skill (which sends agents to `backlog task list` at `full`), the reads listed in [conventions](../../docs/conventions.md) §5.2, and the [user guide](../../docs/user-guide.md).

### Change 2: a pointer at session start

10. **Where.** The `session-start` hook prints the pointer in any folder outside a git repo, not only `~`. In an unregistered repo, and in a repo with no `origin`, it still prints nothing.
11. **What.** For every listed workspace, one line with its folder and its registered repos, and the `factory next --workspace <folder>` command. Naming only the default workspace would give a partial answer that looks complete.
12. **Before work.** One more line: before working in one of these repos, read its workspace's `CLAUDE.md` and its repo doc, and run `factory notices` there. The hook runs only at session start, so a session that moves into a repo later would never see the rules.
13. **No full text.** It prints neither a workspace's `CLAUDE.md` nor its notices, since most sessions started there are about something else.

It also updates the user guide §4 and [distribution](../../docs/distribution.md) §5.

### Living requirements it changes

- [next](../../openspec/specs/next/spec.md): "In-progress work first", "Filters", "Changes ready to archive", "Changes with no slices" and "Label filter on changes", none of which says which boards or repos it covers.
- [hook](../../openspec/specs/hook/spec.md): "Hooks never stop unrelated work", which has both hooks print nothing in a folder with no `origin`.
- [notices](../../openspec/specs/notices/spec.md): none. The notices hook stays as it is.

### Decisions it rests on

- [decision-5](../../backlog/decisions/decision-5%20-%20Claude-Code-sessions-get-the-workspace-context-from-a-user-level-hook.md) holds: the default workspace is never where work lands automatically, and item 9 only reads.
- [decision-18](../../backlog/decisions/decision-18%20-%20The-factory-keeps-one-release-folder-per-version-and-store-clones-beside-them-and-a-launcher-on-PATH-picks-the-version.md) holds: workspaces are not merged. Repo boards inside one workspace are, so each ID is shown with its repo.
- No new decision is recorded: each choice here is cheap to reverse.

### Checked

- `next` took about 24 ms on this repo's board of 189 tasks (ten runs, 2026-12-21). Each further board adds a read of that kind.

### Assumed

> [!question] Guess
> A repo that is itself the workspace and is also registered is listed once, not twice.

> [!question] Guess
> A folder outside git but inside a listed workspace gets no pointer, and neither does a machine with no workspace listed.

> [!question] Guess
> The count of research warnings stays a workspace line: `next` leaves it out inside a product repo.

### Out of scope

- Merging several workspaces into one list.
- Loading a repo's instructions automatically when a session moves into it.
