---
type: idea
title: See what's next across all product repos
description: factory next covers every registered repo, and works inside a repo and outside any workspace.
status: promoted
stage: requirements
priority: medium
change: next-all-repos
tags: [sessions, next, workspace]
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

Settled by grilling on 2026-12-21. The idea held two intents. This doc keeps `factory next`, built first because it fixes something broken today; the pointer at session start moved to [session-pointer.md](session-pointer.md).

### `factory next` covers every registered repo

1. **One list in the workspace.** It holds the workspace's board and the board of each registered repo at `full`: all work in progress first, then all ready tasks by priority, each marked with its repo. One list gives one answer to "what's next?". Accepted cost: priorities set in different repos are ranked against each other.
2. **Changes too.** Changes ready to archive and changes with no slices also come from the checkouts of repos at `specs` and `full`, each marked with its repo.
3. **One limit.** `--limit` (default 5) caps the ready tasks in total. When some are hidden, a ready count per repo shows where the rest are.
4. **Opening a task.** Task lines stay short. The output ends with one line per board shown, giving its repo and folder, since `backlog task view <id>` works only in the folder that holds the board.
5. **Nothing hides the rest.** A repo at `specs` or `full` with no checkout recorded on this machine is named as skipped, with the `factory map <path>` command that records it. One whose board cannot be read is named too. Both leave the exit code at 0, as in `factory index`.
6. **In a registered repo**, `next` shows that repo's work only, wherever its board lives: its own board at `full`, the workspace's tasks labelled with its name at `none` and `specs`.
7. **`--label <repo>`** selects all of that repo's work, also at `full`, where tasks do not carry the repo's label. Any other label stays literal.
8. **Which copy of a board.** Inside a repo, the checkout the person is in, worktrees included. From the workspace, the checkout recorded on this machine. Other branches are not combined; `factory view` shows those.
9. **Listed once.** A repo that is itself the workspace and is also registered is covered once.
10. **Research warnings** are counted in the workspace only, not inside a product repo.
11. **Outside any workspace or repo**, a bare `next` uses the default workspace and says so. In an unregistered repo it fails and names `factory register`.

It also updates the `/factory` skill (which sends agents to `backlog task list` at `full`), the reads listed in [conventions](../../docs/conventions.md) §5.2, and the [user guide](../../docs/user-guide.md).

### Living requirements it changes

- [next](../../openspec/specs/next/spec.md): "In-progress work first", "Filters", "Changes ready to archive", "Changes with no slices" and "Label filter on changes", none of which says which boards or repos it covers; and "Research warnings counted" (item 10).

### Decisions it rests on

- [decision-5](../../backlog/decisions/decision-5%20-%20Claude-Code-sessions-get-the-workspace-context-from-a-user-level-hook.md) holds: the default workspace is never where work lands automatically, and item 11 only reads.
- [decision-18](../../backlog/decisions/decision-18%20-%20The-factory-keeps-one-release-folder-per-version-and-store-clones-beside-them-and-a-launcher-on-PATH-picks-the-version.md) holds: workspaces are not merged. Repo boards inside one workspace are, so each ID is shown with its repo.
- No new decision is recorded: each choice here is cheap to reverse.

### Checked

- `next` took about 24 ms on this repo's board of 189 tasks (ten runs, 2026-12-21). Each further board adds a read of that kind.

### Out of scope

- Merging several workspaces into one list.
- Tasks on other branches and worktrees, which `factory view` shows.
