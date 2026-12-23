---
type: idea
title: Move a repo between footprints
description: Move a registered repo's specs, glossary, tasks, decisions and map between footprints none, specs and full, either way.
status: exploring
stage: requirements
priority: medium
tags: [footprint, register, workspace]
repos: []
---

## Problem

A repo's footprint is chosen when it is registered, and changing it is hand work: about fifteen steps that need knowledge of how `factory register` is built ([onboarding slice](../research/onboarding-slice-teensypilot.md), finding 1). So a team that opts in later has no supported way up, and a person who wants the factory's files out of a repo has no way back down.

## Idea

One supported way to move a registered repo between `none`, `specs` and `full`, in both directions ([TASK-81](../../backlog/tasks/task-81%20-%20Skill-factory-footprint-move-a-repo-between-footprints.md)).

## Why now

The owner wants product repos free of factory files (2026-12-22). TeensyPilot is at `full`, so its board, specs, glossary, map and `docs/agents/` are in its repo.

## Requirements

Being grilled since 2026-12-22.

### Round 1, settled with the owner on 2026-12-22

1. A registered repo moves from any footprint to any other. The move to `none` is built first.
2. `factory footprint <repo> <none|specs|full>` does the move, and the skill `/factory-footprint` asks the questions before it, as `factory register` and `/factory-register` do.
3. When tasks change boards, only open ones move: each is recreated through Backlog.md and gets a new ID. Finished ones stay in the old board's git history, and the repo doc names the last commit that holds it. Copying task files was ruled out, since conventions §5.2 allows no write to a tool's files. Accepted cost: finished tasks no longer show in `factory view` or `factory links`.
4. All decisions move, whatever their status, recreated on the new board; on the workspace's they get the `<repo>:` title prefix. The command prints old and new numbers side by side.
5. In the product repo the command prepares a new branch. A person reviews it, commits and opens the pull request.
6. Git history is never rewritten. After a move to `none`, the files stay in past commits.
7. The command refuses to start when the repo or the workspace has uncommitted changes, or when a task of the repo is In Progress, other worktrees and branches included. Open changes nobody is working on move with the specs.
