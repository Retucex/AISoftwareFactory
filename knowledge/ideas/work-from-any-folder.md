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

Settled by grilling on 2026-12-22, in two rounds. Four parts, each a change of its own, built in this order; only part 3 depends on another, part 2.

### 1. Sessions outside a repo, and starting a task

**What a session loads**

1. In a folder outside any git repo with a registered checkout at any depth below it, such as `~/source/repos`, the session hooks give the workspace's instructions and its active notices, those with `repos` labelled. The home folder and the folders above it never count, so `~` stays cheap.
2. In any other folder outside a repo, the session gets the short pointer [session-pointer](session-pointer.md) settled. That idea is promoted with this part, since both change the same hook.
3. With the full instructions comes a list of the registered repos, each with its footprint and checkout. It is a hook of its own: Claude Code cuts each hook's output at 10,000 characters, and the workspace `CLAUDE.md` template is already 9,736 bytes. People run `factory adapter` again once after upgrading, and `factory doctor` says when the hook is missing.
4. When repos of several workspaces are below the folder, one loads in full: the default if it has repos there, else the first listed that does. The others get the pointer's lines. Several full sets could give conflicting rules.
5. An unregistered repo stays as it is: nothing loads.

> [!question] Guess
> The 10,000-character limit comes from the comment in `HookCommand.cs`; it was not measured again.

**Commands**

6. `notices`, `links`, `index` and `view` work in any folder outside a repo, writes included. They use the workspace the folder resolves to by item 4, else the default one, and name it in the output.
7. In a repo, `factory next` lists that repo's work, then one line counting the ready tasks in other repos. `--all` lists everything. Part 2 adds global tasks to the count.

**`factory work <task>`**

8. From any folder it prints the task's repo and checkout, where its specs, glossary and skills' config are, the folder to run `backlog` in, and the full text of the notices that apply.
9. It gives the path of the workspace `CLAUDE.md` and says to read it if it is not loaded, rather than printing about 10 KB at each switch of task.
10. It only reads. Setting the status stays with `backlog task edit`.
11. It looks in the current workspace and its repos' boards, then in the machine's other workspaces. When the ID matches several tasks it lists them and asks for `--repo` or `--workspace`; it never guesses.
12. A task of several repos gives each repo's context. A repo with no checkout on this machine is named, with how to record one.
13. The workspace `CLAUDE.md` and the `/factory` skill tell agents to run it before work on a task, also when they change repo within a session.

### 2. Global work

1. A task is **global** only with the label `global`, which `factory index` knows and `factory register` refuses as a repo name. It does not combine with a repo label.
2. A task may carry several repo labels, and then shows under each.
3. An open task with neither is **unassigned**: `factory index` warns, never failing `--check`, and only on the board of a workspace with a registered repo. A repo's own board at `full` is exempt, since its tasks are that repo's.
4. A doc is global when its `repos` list is empty, as notices already work. Accepted cost: a doc with a forgotten repo looks global.
5. A decision belongs to the repo its title starts with (`<repo>: ...`, as the domain docs ask at `none` and `specs`), else it is global. Accepted cost: a mistyped prefix looks global.
6. A global change lives in the workspace's own `openspec/`. In a personal workspace, which has none, `/factory-promote` creates it when the first one is needed.
7. `factory work` on a global task gives the workspace and the notices that apply everywhere.

### 3. Switching repo in `factory view`

1. The view shows All, Global or one registered repo. The top bar always names which, and every list and count follows it.
2. `R` opens a list of the choices with their open-task counts; `[` and `]` step through them.
3. It opens on the repo the person is in, else on All. `--repo <name>` picks another.
4. With a repo chosen, it shows that repo's items, plus notices that apply everywhere, since they are in force there. Other global items are one key away. Unassigned tasks show only in All.
5. Repos at `specs` and `full` are read from their recorded checkouts, and watched, as the workspace is. Items of another board are marked with their repo, since IDs collide, and an update runs in the folder of its own board.
6. Status, label and sort choices stay when the repo changes. Following a link to an item the choice hides switches to its repo, and `Backspace` switches back.
7. `g` opens the chosen repo's map when no item says otherwise.

### 4. Registration

1. A repo with no `origin` is matched by its recorded checkout path, worktrees included, by the hooks, the guard and every command. Moving the folder breaks the match, and the message names the command that records the new path.
2. `factory index` warns when a repo registered without a URL has since gained an `origin`.
3. `factory register --all <folder>` finds the git repos below the folder that no workspace registers and shows a checklist with nothing ticked, since such a folder also holds other people's projects. With no terminal it only lists them; `--yes` registers them all. All are registered at `none`.
4. `--no-map` leaves the product repo untouched: no `.groma` link and no exclude line, and so no map. The default keeps the map: agents read less code with it, and git never shows the link.

### Open questions

1. **Which command records a moved checkout?** `factory map <path>` does it today, but it refuses a repo with no `origin` and would create the map `--no-map` left out. Claude recommends letting `factory register <path> --name <repo>` record the new path of a repo already registered. Settle it when part 4 is promoted.

### Living requirements it changes

- [hook](../../openspec/specs/hook/spec.md): "Session start prints the workspace context", "Guard refuses new factory files" and "Hooks never stop unrelated work" (parts 1, 4).
- [notices](../../openspec/specs/notices/spec.md): "Session start loads notices" (1).
- [next](../../openspec/specs/next/spec.md): "Next in a registered repo" (1, 2) and "Next in an unregistered repo" (4).
- [copilot-adapter](../../openspec/specs/copilot-adapter/spec.md) and [doctor](../../openspec/specs/doctor/spec.md): the new hook (1).
- [factory-skills](../../openspec/specs/factory-skills/spec.md): "Front door" (1), and `/factory-promote` creating `openspec/` (2).
- [links](../../openspec/specs/links/spec.md): new, running outside a workspace (1).
- [index](../../openspec/specs/index/spec.md): "Labels and changes agree" (2), and new ones for running outside a repo (1), unassigned tasks (2) and a gained `origin` (4).
- [view](../../openspec/specs/view/spec.md): "Same join as links", "Updates through the tools", "Live and parallel work", "Hand-off to groma's map", and new ones for the switch (3).
- [register](../../openspec/specs/register/spec.md): "Repo name" (2), "Footprint decides where files go", "Nothing overwritten", "Map set up and scanned", and new ones for `--all` and `--no-map` (4).
- A new spec for `factory work` (1).

It also updates the [user guide](../../docs/user-guide.md) §3, §4 and §6, [conventions](../../docs/conventions.md) §2 and §4, [distribution](../../docs/distribution.md) §5, and the workspace `CLAUDE.md` template.

### Decisions

- [decision-23](../../backlog/decisions/decision-23%20-%20Outside-any-repo-a-command-or-session-works-in-the-workspace-its-folder-resolves-to-and-may-write-there.md), recorded from this grilling: outside a repo, work happens in the workspace the folder resolves to, writes included. It amends [decision-5](../../backlog/decisions/decision-5%20-%20Claude-Code-sessions-get-the-workspace-context-from-a-user-level-hook.md).
- [decision-18](../../backlog/decisions/decision-18%20-%20The-factory-keeps-one-release-folder-per-version-and-store-clones-beside-them-and-a-launcher-on-PATH-picks-the-version.md) holds: workspaces are not merged. Part 3 switches repos inside one workspace.
- [decision-3](../../backlog/decisions/decision-3%20-%20Zero-footprint-in-repos-whose-team-has-not-opted-in.md) holds.
- Every other choice here is cheap to reverse, so it is recorded only in this doc.

### Out of scope

- Merging several workspaces into one list or view. Switching workspaces in the view stays [TASK-168](../../backlog/tasks/task-168%20-%20factory-view-switches-between-this-machines-workspaces.md).
- Moving a repo from `full` back to `none` ([TASK-81](../../backlog/tasks/task-81%20-%20Skill-factory-footprint-move-a-repo-between-footprints.md)).
- A map folder outside the repo, which waits on groma ([TASK-7](../../backlog/tasks/task-7%20-%20Ask-groma-upstream-for-an-outside-repo-bundle-path.md)).
- Loading a repo's context without being asked when a session moves into it: `factory work` is the way.
