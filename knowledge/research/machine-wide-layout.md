---
type: research
title: What the factory keeps on a machine
description: Options for where pinned tools live, how factory reaches PATH, where store clones go, and several workspaces.
status: stable
stage: design
tags: [install, path, stores, factory-view]
repos: []
stale_after: 2027-03-19
sources:
  - title: Install, release folders and doctor today
    resource: ../../docs/distribution.md
  - title: The decision that placed store clones
    resource: ../../backlog/decisions/decision-14%20-%20A-referenced-store-is-a-git-URL-OpenSpecs-registry-holds-its-local-path-and-doctor-clones-it-when-missing.md
  - title: The owner's machine, measured 2026-12-19
    resource: https://github.com/Retucex/AISoftwareFactory
---

> [!note] Decided
> The owner accepted the recommendation on 2026-12-19: [decision-18](../../backlog/decisions/decision-18%20-%20The-factory-keeps-one-release-folder-per-version-and-store-clones-beside-them-and-a-launcher-on-PATH-picks-the-version.md).

## Question

What does the factory keep per machine, and how is it reached: the pinned tools, `factory` on `PATH` for people and for agents, shared store clones, and what `factory view` shows with several workspaces (TASK-89)?

## Findings

### Today

| What | Where | Note |
|---|---|---|
| Pinned tools | `~/.local/share/factory/<version>/` (`FACTORY_HOME` overrides) | 300 MB per version; five versions here, 1.5 GB. Nothing removes old ones |
| `factory` on `PATH` | Nothing puts it there: `eval "$(<release>/bin/factory env)"` in each shell | A shell with no such line finds no `factory` |
| Absolute paths to a release | The Claude Code hooks, and each workspace's `CLAUDE.md` | Change with every upgrade |
| Store clones | `~/.local/share/factory/stores/<id>` (decision-14) | Beside the version folders, shared by all of them |
| Machine lists | `~/.config/factory/workspaces` and `checkouts` | |
| `factory view` | One workspace: the folder's, or `--workspace` | It does not read the workspaces list |

### 1. Where pinned tools live

| Option | For | Against | Existing installs |
|---|---|---|---|
| **A. One folder per version** (today) | Workspaces on different versions coexist; an upgrade cannot break another workspace | Disk; old versions pile up | No change |
| **B. One current version** | Small, one path | Two workspaces on different versions cannot both work | Others' pins break |
| **C. A shared tool store** (one folder per tool version, linked from each release) | Saves the repeats between releases | npm dependencies are locked per release, so this means rebuilding part of npm | Reinstall |

A with a command that removes versions no listed workspace names gives most of C's saving.

### 2. How `factory` gets on PATH

| Option | Shells | Agents | Against |
|---|---|---|---|
| **A. `eval` line** (today) | A profile line naming a version | Prefix each command | The line goes stale at each upgrade |
| **B. A stable launcher**, `~/.local/bin/factory`, that picks the version from the nearest `factory.yml`, else the newest | Works with no profile line where `~/.local/bin` is on `PATH` | A bare `factory` works; `backlog` and `openspec` still need `factory env` | One more file to install and check |
| **C. Launchers for every tool**, `backlog`, `openspec` and `groma` too | Everything works bare | No prefix | Shadows tools the person installed themselves, which distribution §2 promises not to do |
| **D. direnv or similar** | Right version per folder | Depends on how the agent starts shells | Another tool to require |

With B, hooks and workspace `CLAUDE.md` files could name the launcher instead of a version, which removes the path that changes at each upgrade.

> [!question] Guess
> That agents' shells have `~/.local/bin` on `PATH` in general. Windows needs its own place.
>
> Checked for Claude Code on 2026-12-19, on one machine: its shell has the folder, as the systemd user session does, and Claude Code's own command is installed there. A bare `env -i` bash, sh or zsh does not have it. So it is usual, not certain, and `factory doctor` warns when it is missing.

### 3. Where shared store clones live

| Option | For | Against | Decision-14 |
|---|---|---|---|
| **A. `<data folder>/stores/<id>`** (today) | Built; survives upgrades; a clone elsewhere can still be registered | A store's clones mix with release folders in one listing | Unchanged |
| **B. A folder the person picks once** | Clones sit with their other code | One more setting; agents must look it up | Amended |
| **C. Beside each workspace** | Visible | One id, several clones; OpenSpec's registry allows one | Reversed |

Version folders and `stores/` share a parent, so a clean-up command must match version names only.

### 4. `factory view` with several workspaces

| Option | For | Against |
|---|---|---|
| **A. One workspace at a time** (today) | Simple; ids are unique within it | Switching means quitting |
| **B. A switcher**: a key lists the machine's workspaces and opens one | Small; no merged ids | Never shows two at once |
| **C. All merged** | One list of everything | `TASK-7` can exist twice; load time is the sum; links across workspaces do not exist |

Outside a workspace, the view fails today. With the list at hand it could open the switcher, or the default workspace.

## Recommendation

1. **Tools: keep one folder per version**, and add a clean-up that names the versions no listed workspace uses and asks before removing each.
2. **PATH: the stable launcher (B)** for `factory` only. Keep `factory env` for the other tools.
3. **Stores: keep decision-14's folder.**
4. **View: a switcher**, after someone has two workspaces they use daily.

None breaks an existing install: the version folders and `factory env` keep working, and decision-14 stands. The launcher and the clean-up are the two pieces worth building first, each an OpenSpec change of its own.
