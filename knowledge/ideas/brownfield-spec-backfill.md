---
type: idea
title: Backfill specs in a brownfield repo
description: How a brownfield repo gets its first specs (grow with the work, touched backfill, full backfill) and a backfill skill.
status: new
stage: ideation
priority: medium
tags: [brownfield, openspec, specs, groma, onboarding]
repos: []
---

## Problem

When a brownfield repo is registered, its OpenSpec store starts empty, whatever the footprint. [Conventions §2.5](../../docs/conventions.md) gives a single rule: "Specs are written only for the parts being changed, so coverage grows with the work." There is no further guidance, and that leaves three gaps:

- **Old behaviour shows up as new.** In the [TeensyPilot slice](../research/brownfield-slice-teensypilot.md), the first change's deltas were all `ADDED`, including behaviour the code already had. Once archived, the living spec cannot tell what the change introduced from what was already true, and the proposal's Capabilities overstates the change.
- **Grilling has nothing to read.** [Workflow §2](../../docs/workflow.md) step 2 starts the interview from the living specs the idea touches. On a fresh brownfield repo there are none, so the interview starts from whatever the agent happens to read in the code, and that is where guesses get in. TeensyPilot's "`map()` truncates" claim (it rounds) reached a requirement title before the characterisation tests caught it.
- **The toolkit uses a second approach it never documented.** [TASK-83.1](../../backlog/tasks/task-83.1%20-%20Backfill-the-toolkits-living-specs.md) wrote the toolkit's ten specs straight into `openspec/specs/` without a change: they record what already ships, so there was nothing to propose. Nothing offers that path to product repos or says when to take it.

## Idea

Name three ways to seed specs and say when to use each:

| Mode | What is written | When |
|---|---|---|
| **Grow with the work** (default, as today) | Nothing up front. Each change's deltas cover what it touches. | Most repos, most of the time. Costs nothing at registration. |
| **Touched backfill** | Before promotion, the capabilities the change will touch are backfilled into `openspec/specs/` from the current code, so the change's deltas are true `MODIFIED`/`ADDED`/`REMOVED` against a baseline. | A change to existing behaviour in a capability that has no spec yet. Proposed as the default step at promotion on brownfield repos. |
| **Full backfill** | One spec per capability the repo ships, as TASK-83.1 did for the toolkit. | A team moving a repo to `specs` or `full` that wants a baseline; a repo many others rely on but that rarely changes; before a large rework. |

A backfill writes straight to `openspec/specs/` and opens no change, because it changes no requirement (the same reasoning as the fast lane). It is recorded as a single Backlog.md task.

Provide a skill (working name `/factory-backfill`) that:

1. Takes a repo and a scope: one capability, a list of them, or "all".
2. Reads the repo's groma map (`groma view --plain`) to find the elements behind each capability, then reads their code, tests and existing docs (the `resource` links in the repo doc).
3. Writes `openspec/specs/<capability>/spec.md` with requirements and scenarios. Each requirement says where its evidence is: a test that pins it, the code that implements it, or a doc. A requirement backed only by reading code, with no test or measurement, gets a `> [!question] Guess` callout.
4. Runs `openspec validate --specs --strict` in the store.
5. Lists the guesses as candidates for characterisation tests, either as a follow-up task or in the backfill task's summary.

At footprint `none` the specs go to `targets/<repo>/openspec/` as usual and stay private and partial ([conventions §2.1](../../docs/conventions.md) rule 3). When the team moves up a level, they become part of the seed it chooses from.

## Why now

The toolkit has now done one brownfield slice and one full backfill of its own, so both approaches have been tried once. Groma maps are now set up at registration ([decision-16](../../backlog/decisions/decision-16%20-%20A-workspace-has-its-own-groma-map-only-when-it-holds-code-of-its-own.md), archived change `groma-maps`), which gives a backfill a way to find capabilities in the code without reading all of it. The next brownfield repo to be registered will run into the same empty store.

## Requirements

<!-- Grilling's result: decisions, constraints and open questions. Unchecked claims get a > [!question] Guess callout. -->

Not grilled yet. Open questions to settle:

- Is a touched backfill the default at promotion on brownfield repos, or is it only offered? Does promotion detect "the capability has no living spec but the code exists"?
- How is "a capability" found in an existing repo: from groma elements, from the team's docs, or from the user?
- Where is a requirement's evidence recorded: inline in the requirement text, or in a section of the spec? Does OpenSpec's strict validation accept that?
- Should `factory index` warn about a change that `ADDED` a requirement for behaviour a backfill already covers?
- Is the backfill a skill alone, or also a `factory` command (for example one that scaffolds empty specs from groma elements)?
- Does a full backfill belong in `factory-footprint` when a repo moves up from `none`?

> [!question] Guess
> A backfill needs no OpenSpec change because it changes no requirement. This holds when the backfill is faithful to the code. A backfill that "tidies" behaviour while it writes it down would be a requirement change, and should go through a change instead.

> [!question] Guess
> The groma map is detailed enough to match capabilities to code. So far that is only shown for the toolkit's own map and TeensyPilot's.
