---
type: idea
title: Relationships between repos, and an overseer over many workspaces
description: How repos depend on each other (uses, builds, deploys, documents), and acting on it across workspaces.
status: new
stage: ideation
priority: medium
tags: [multi-repo, multi-team, architecture, landscape, workspaces]
repos: []
---

## Problem

The factory works on one repo at a time. A workspace registers several repos, but nothing records how they relate, so nothing can answer:

- I am changing this reusable workflow: which repos call it, and at which version?
- This API changed: which docs pages describe it, and which repos consume it?
- This change needs work in three repos, in an order: where is that order kept, and who sees it?
- Across all our teams' workspaces, which repos are blocked on another team's change?

[Organisation-wide architecture](../research/org-architecture.md) already proposes a landscape (`system` and `interface` docs in a workspace's `architecture/`, rebuilt from groma maps), and conventions §2 already has team and org workspaces above personal ones. But the landscape only knows relationships groma finds in code, and it is a view, not something that acts. Non-code repos ([non-code systems](non-code-systems.md)) add relationships groma cannot see: a pipeline repo **builds** and **deploys** others, a docs repo **documents** others.

## Idea

### 1. Relationship types, recorded where they can be found again

| Relationship | Example | Found by |
|---|---|---|
| uses (an interface) | service A calls service B's API; repo C imports package D | groma (code), `interface` docs |
| uses (a pipeline) | repo A's workflow calls `org/ci/.github/workflows/build.yml@v2` | parsing workflow YAML, no AI |
| builds, deploys | the `infra` repo's pipeline deploys repo A | pipeline YAML (checkout and `resources.repositories`), curation |
| documents | the docs repo's `api/` section describes repo A's spec X | the docs map, curation |
| reads specs from | repo A at footprint `none` reads store S | repo doc `store` key (exists) |

Each one is an edge in the landscape with a version where there is one (`@v2`, a package range). Most edges can be found by a script and refreshed like the landscape itself; the rest are curated and survive refreshes.

### 2. What the edges are for

- **Blast radius at ideation**: an idea's `repos:` plus the edges give the repos, owners and docs a change touches, before any spec is written.
- **Cross-repo changes**: one OpenSpec change whose slices live in several repos, each slice a task with its repo named, linked by dependencies in the order they must land (release template v2, then move each consumer). The order is in the task dependencies, which Backlog.md already has.
- **Drift**: when a spec archives, the pages that document it are flagged; when a template releases a major version, consumers still on the old one are listed.
- **Asks to other teams**: an edge into a repo that has not adopted the factory becomes a `question` doc or an issue in that team's tracker, through the normal channels (README principle 7).

### 3. The overseer is a team or org workspace that acts

"Many factories" already has a place: each team's workspace is a factory instance, and an org workspace sits above them (conventions §2, the "many teams" row). What an overseer adds is that it **acts**, not only shows:

- runs the landscape refresh on a schedule over all registered repos and workspaces;
- raises drift and blast-radius findings as tasks on the right workspace's board;
- holds cross-repo changes and shows their slices across workspaces in one view (the [unified work view](../research/unified-work-view.md) at org scope).

Proposal: keep it in the toolkit, as commands an org workspace runs (`factory landscape`, drift checks) and a skill for cross-repo changes. Split it into its own project only when it has to run as a service: webhooks, a schedule outside anyone's machine, permissions across many orgs.

> [!question] Guess
> An overseer does not need a new place in the glossary: it is an org (or team) workspace with scheduled commands. If it gets its own state that no workspace holds, it would.

## Why now

The landscape research is still a draft, and its trial needs "a second, related repo". Recording the relationship types now, before the aggregator is written, keeps the landscape's format from being code-only. Pipeline and docs repos are also where cross-repo edges are easiest to find without AI (a `uses:` line is an exact reference), so they make a cheap first trial.

## Requirements

<!-- Grilling's result: decisions, constraints and open questions. Unchecked claims get a > [!question] Guess callout. -->

Not grilled yet. Open questions to settle:

- Are edges kept in `system` docs (as the landscape research has it), in repo docs, or in their own type?
- Does a cross-repo change live in the workspace's store, with each slice naming its repo? How does it archive when its repos are at different footprints?
- What runs the overseer's schedule: a CI job in the org workspace repo, a scheduled agent, or a person running a command?
- How does an org workspace cope with team workspaces on different toolkit releases?
- What does the overseer see in repos it has no access to? Registered `footprint: none` repos can be private to another team.
- Is this a separate product? The default above says no until it needs to run as a service.

> [!question] Guess
> Backlog.md task dependencies can link tasks on boards in different workspaces. Its Backlog.md workspace feature shows several boards, but cross-board dependencies are not checked.
