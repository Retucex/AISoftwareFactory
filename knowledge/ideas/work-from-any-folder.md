---
type: idea
title: Work on any registered repo, or on none, from any folder
description: Sessions, tasks and factory view follow the repo being worked on, not the start folder; some work has no repo.
status: promoted
stage: requirements
priority: high
change: work-from-any-folder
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

Settled by grilling on 2026-12-22, in two rounds. The idea held four intents. This doc keeps the first, sessions outside a repo and starting a task, and is promoted with [session-pointer](session-pointer.md), which changes the same hook. The others are ideas of their own: [global-work](global-work.md), then [view-repo-switch](view-repo-switch.md), which needs it, and [easier-registration](easier-registration.md).

**What a session loads**

1. In a folder outside any git repo with a registered checkout at any depth below it, such as `~/source/repos`, the session hooks give the workspace's instructions and its active notices, those with `repos` labelled. The home folder and the folders above it never count, so `~` stays cheap.
2. In any other folder outside a repo, the session gets the short pointer [session-pointer](session-pointer.md) settled. That idea is promoted with this part, since both change the same hook.
3. With the full instructions comes a list of the registered repos, each with its footprint and checkout. It is a hook of its own: Claude Code cuts each hook's output at 10,000 characters, and the workspace `CLAUDE.md` template is already 9,736 bytes. People run `factory adapter` again once after upgrading, and `factory doctor` says when the hook is missing.
4. When repos of several workspaces are below the folder, one loads in full: the default if it has repos there, else the first listed that does. The others get the pointer's lines. Several full sets could give conflicting rules.
5. An unregistered repo stays as it is: nothing loads.

> [!note] Found when promoting, 2026-12-22
> The limit holds: over 10,000 characters, Claude Code gives the model a file path and a preview of up to 2,000 (its hooks reference). With today's template the hook already prints 10,208 in a registered repo. So the change also makes the hook tell the agent to read the file when its text does not fit, and shortens the template. The owner has not reviewed this addition.

**Commands**

6. `notices`, `links`, `index` and `view` work in any folder outside a repo, writes included. They use the workspace the folder resolves to by item 4, else the default one, and name it in the output.
7. In a repo, `factory next` lists that repo's work, then one line counting the ready tasks in other repos. `--all` lists everything.

**`factory work <task>`**

8. From any folder it prints the task's repo and checkout, where its specs, glossary and skills' config are, the folder to run `backlog` in, and the full text of the notices that apply.
9. It gives the path of the workspace `CLAUDE.md` and says to read it if it is not loaded, rather than printing about 10 KB at each switch of task.
10. It only reads. Setting the status stays with `backlog task edit`.
11. It looks in the current workspace and its repos' boards, then in the machine's other workspaces. When the ID matches several tasks it lists them and asks for `--repo` or `--workspace`; it never guesses.
12. A task of several repos gives each repo's context. A repo with no checkout on this machine is named, with how to record one.
13. The workspace `CLAUDE.md` and the `/factory` skill tell agents to run it before work on a task, also when they change repo within a session.

### Living requirements it changes

[hook](../../openspec/specs/hook/spec.md), [notices](../../openspec/specs/notices/spec.md), [next](../../openspec/specs/next/spec.md), [copilot-adapter](../../openspec/specs/copilot-adapter/spec.md) and [doctor](../../openspec/specs/doctor/spec.md), with two new specs: `workspace-lookup` and `work`. The change's deltas name each requirement.

### Decisions it rests on

- [decision-23](../../backlog/decisions/decision-23%20-%20Outside-any-repo-a-command-or-session-works-in-the-workspace-its-folder-resolves-to-and-may-write-there.md), recorded from this grilling: outside a repo, work happens in the workspace the folder resolves to, writes included. It amends [decision-5](../../backlog/decisions/decision-5%20-%20Claude-Code-sessions-get-the-workspace-context-from-a-user-level-hook.md).
- [decision-18](../../backlog/decisions/decision-18%20-%20The-factory-keeps-one-release-folder-per-version-and-store-clones-beside-them-and-a-launcher-on-PATH-picks-the-version.md) and [decision-3](../../backlog/decisions/decision-3%20-%20Zero-footprint-in-repos-whose-team-has-not-opted-in.md) hold.
- Every other choice here is cheap to reverse, so it is recorded only in this doc.

### Out of scope

- Merging several workspaces into one list.
- Loading a repo's context without being asked when a session moves into it: `factory work` is the way.
