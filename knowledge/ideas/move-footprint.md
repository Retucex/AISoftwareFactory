---
type: idea
title: Move a repo between footprints
description: Move a registered repo's specs, glossary, tasks, decisions and map between footprints none, specs and full, either way.
status: promoted
stage: requirements
priority: medium
change: move-footprint
tags: [footprint, register, workspace]
repos: []
---

## Problem

A repo's footprint is chosen when it is registered, and changing it is hand work: about fifteen steps that need knowledge of how `factory register` is built ([onboarding slice](../research/onboarding-slice-teensypilot.md), finding 1). So a team that opts in later has no supported way up, and a person who wants the factory's files out of a repo has no way back down.

## Idea

One supported way to move a registered repo between `none`, `specs` and `full`, in both directions ([TASK-81](../../backlog/tasks/task-81%20-%20factory-footprint-gets-the-team-agreement-then-moves-a-repo.md)).

## Why now

The owner wants product repos free of factory files (2026-12-22). TeensyPilot is at `full`, so its board, specs, glossary, map and `docs/agents/` are in its repo.

## Requirements

Settled by grilling with the owner on 2026-12-22.

### What must be true

**The move**

1. `factory footprint <repo> <none|specs|full>` moves a registered repo from any footprint to any other: its specs, glossary, skills' config, playbook and map, and to or from `full` its board. Each move only takes files into the repo or only takes them out.
2. It starts from the latest default branch of the remote, which it fetches first; when the fetch fails it stops. With no remote it uses the local default branch.
3. In the product repo it prepares a new branch. A person reviews it, commits and opens the pull request. Git history is never rewritten.
4. It refuses to start when the repo or the workspace has uncommitted changes, or when a task of the repo is In Progress, other worktrees and branches included. Open changes nobody is working on move with the specs.
5. When files leave the repo, the new footprint takes effect at once, and the pull request only removes what is left over.
6. When files enter the repo, the workspace stays in charge until the pull request is merged. The same command, run again, then checks that the files have arrived, switches over and removes the workspace's copies. When those copies changed in the meantime, it stops and shows the differences.

**Tasks and decisions, when they change boards**

7. Only open tasks move, recreated through Backlog.md with new IDs. The repo doc names the last commit that holds the old board.
8. All decisions move, whatever their status, recreated the same way. On the workspace's board they get the `<repo>:` title prefix.
9. The command prints old and new numbers side by side. It updates them in what moves (specs, open changes, glossary, open tasks, decisions) and in the workspace's own docs. It leaves archived changes, code and commit messages alone, and lists the mentions it finds in code. A mention of a finished task keeps its old number.

**Skills' config, map and tracker**

10. The skills' config is written again for the new footprint. When someone edited it, the command shows the difference and asks before dropping the edits; without a terminal it stops and lists the files. A `playbook.md` moves unchanged.
11. When the map enters the repo, groma's block is added to `AGENTS.md` or `CLAUDE.md`, as registering does; when it leaves, only that block is removed.
12. A move to `none` keeps the map through the `.groma` link, unless `--no-map` is given.
13. A repo whose tasks are in the team's own tracker cannot move to `full`; the message names `specs`. Between `none` and `specs` it keeps its tracker.

**Agreement and first use**

14. The skill `/factory-footprint` asks who else works in the repo and needs a clear yes from someone who can speak for them, in both directions, since moving down takes away files a team may use. The command does not ask.
15. TeensyPilot moves to `none` as soon as that direction works (the owner, when slicing; first agreed as the change's last task). `personal-factory` runs `factory refresh` first, and the owner reviews and merges the pull request.

### Living requirements it changes

No living requirement covers a move. It adds a spec for the command, and [factory-skills](../../openspec/specs/factory-skills/spec.md) gains the skill. It relies on `--no-map` and the key `map: none` from the change [easier-registration](../../openspec/changes/archive/2026-12-23-easier-registration/proposal.md) (TASK-199), so it is built after that.

### Decisions taken

- **The move to `none` is built first:** it is the one the owner needs.
- **A command and a skill, not a skill alone:** the move is about fifteen exact steps, which an agent could get wrong.
- **Finished tasks stay behind.** Copying task files keeps notes and dates, but conventions §5.2 allows no write to a tool's files; recreating finished tasks loses their dates. Accepted cost: they no longer show in `factory view` or `factory links`.
- **History stays.** Rewriting it breaks every existing clone, and would erase the finished tasks.

### Out of scope

- Moving a repo to another workspace.
- Writing specs for existing code when a repo moves up ([brownfield-spec-backfill](brownfield-spec-backfill.md)).
- A map folder outside the repo, which waits on groma (TASK-7).

The command leaves its edits in the workspace uncommitted, for the person to review and commit like the branch (the owner, when slicing).
