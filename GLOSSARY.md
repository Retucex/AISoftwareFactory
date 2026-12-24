---
type: glossary
title: Glossary
description: Canonical terms for the factory; use these words in docs, prompts and skills.
---

# AISoftwareFactory

The factory takes software from idea to upkeep with agents doing most of the work and humans steering, adopted one person at a time.

## Places

**Toolkit**:
This repo, shipped as a distribution: its own skills, prompts, agents, templates and scripts, plus a pinned set of upstream tools it installs alongside them. It is also a workspace for its own development, but never holds other projects' work.
_Avoid_: factory (for the repo), framework, wrapper

**Workspace**:
A personal, team or org location that holds ideas, research, questions, and any specs, tasks or maps kept outside a product repo.
_Avoid_: hub, vault

**Product repo**:
A code repository the factory works on; it hosts factory files only if its team has chosen to.
_Avoid_: target, project

**Store**:
A git repo whose `openspec/` other repos read as shared requirements, or that holds the specs of a repo with footprint `none`. Every team or org workspace is also a store.
_Avoid_: spec repo, requirements hub

**Backlog.md workspace**:
Backlog.md's own feature for showing several child projects on one board. Always written in full; never the bare word "workspace".
_Avoid_: workspace (unqualified)

**Global**:
Belonging to a workspace but to none of its registered repos; said of a task, doc, decision or change.
_Avoid_: shared, common, workspace task

**Unassigned**:
Said of a task that names neither a repo nor global, so nobody has said where it belongs.
_Avoid_: unlabelled, orphan

**Board**:
A Backlog.md `backlog/` folder with its tasks and decisions. Each registered repo has its own; the workspace's own holds work of no repo, of several, or whose repo is not known yet.
_Avoid_: backlog (for the folder), tracker

**Short**:
The 1 to 5 letters that start the task IDs of a repo's board and name the repo, as `TP` in `TP-14`.
_Avoid_: prefix (for the word itself; `--prefix` is the option), key, code

**Footprint**:
How much of the factory a product repo's team has let into the repo: `none`, `specs` or `full`.
_Avoid_: adoption level, mode, profile

## Flow

**Stage**:
A label for what kind of work something is (ideation, requirements, research, design, build, test, release, operate), not a gate that has to happen in order.
_Avoid_: phase, step, implementation, testing, deployment, maintenance

**Promotion**:
When an accepted idea becomes an OpenSpec change. For a new product, promotion also creates the product repo.
_Avoid_: graduation, conversion

**Slice**:
A small end-to-end piece of a change that can be built, tested and reviewed on its own; a change is split into slices, each one task, linked by dependencies.
_Avoid_: subtask, ticket

**Map**:
The record of an effort too big for one change: where it is heading, what is decided, what is not yet specified, and what is out of scope. Work hangs off it as decision tasks.
_Avoid_: roadmap, epic, plan

**Decision task**:
A task under a map that settles one open point, by research, prototype, grilling or building, and is marked as work for an agent or for a human.
_Avoid_: spike, ticket

**Fast lane**:
A change that does not change any requirement (a fix that restores specified behaviour, a refactor, a dependency bump), so it gets one task and no OpenSpec change.
_Avoid_: small fix, hotfix

**Factory skill**:
A skill the toolkit itself ships, named `factory-<verb>`; the front door is plain `factory`.
_Avoid_: our skills, own skills, custom skill

**Fork**:
A factory skill started as a copy of an upstream skill, which records where it came from.
_Avoid_: patch, wrapper

**Upstream skill**:
A skill from a pinned skills repo, used as it is.
_Avoid_: external skill, third-party skill

**Retrospective**:
A look back at a piece of work: what was missing while doing it, and what follows from each gap.
_Avoid_: findings doc, retro (in prose), post-mortem

**Finding**:
One gap a retrospective records, with how it was worked around and its follow-up; it concerns either the toolkit or one product.
_Avoid_: lesson, issue

**Operator**:
The person or team running the factory on a piece of software, who decides what it does there.
_Avoid_: user, owner (for this meaning)

**Playbook**:
An operator's own description of what the factory does in test, release and operate, linking any skills, scripts and docs to use.
_Avoid_: runbook, pipeline, release config

**Notice**:
A short, temporary instruction loaded into every session until it is switched off or its end condition is met.
_Avoid_: reminder, rule, memory, steering

## Sharing

**System of record**:
The one tool whose state is authoritative for an item; any copy elsewhere is a mirror that takes its state from it.
_Avoid_: source of truth (when it means a tool rather than a file)

**Working copy**:
A private draft held in an adopter's workspace (specs, decisions, questions). Others only see what is published through their own channels.
_Avoid_: shadow spec

**Issue tracker**:
A team's own tool for tracking work (for example Jira or GitHub Issues). Where it exists it is the system of record for status.
_Avoid_: tracker (when Backlog.md is meant), board

**Issue**:
An item in a team's issue tracker.
_Avoid_: ticket, task (for this meaning)

**Task**:
An item in Backlog.md; a working copy linked to an issue when the team's issue tracker owns status.
_Avoid_: ticket, issue (for this meaning)

**Adapter**:
Stack-specific setup that makes the toolkit run on a given AI tool or stack.
_Avoid_: plugin, integration (for this meaning)

**Model tier**:
What a factory skill or subagent asks for instead of a model: fast, default or deep. An adapter maps it to a model of its AI tool.
_Avoid_: model (in factory text), level

**Bridge**:
What connects the factory to a team's own issue tracker or wiki: it reads an item there by its URL, and keeps no copy of it.
_Avoid_: adapter, connector
