---
type: idea
title: Retrospectives as a doc type and a skill
description: A retrospective doc type and a /factory-retro skill that turns a session into findings and follow-up tasks.
status: new
stage: ideation
priority: medium
tags: [retrospective, skills, conventions, workflow]
repos: []
---

## Problem

The first retrospective ([notices session](../research/notices-session-retrospective.md)) produced decision-17 and nine tasks, so retrospectives pay off. But there was no format and no step for writing one:

- **No doc type fits.** It went in as a `research` note. Research answers a question from sources and goes stale (`draft`, `stable`, `stale_after`). A retrospective looks back at a session; its "sources" are commits and board changes, and it never goes stale. It is either acted on or not.
- **No skill.** The agent worked out the shape from the research template and did the rest from memory: reading back over the session, finding what was missing, creating follow-up tasks, linking them. The retrospective itself found that this is the pattern that fails (steps that depend on the agent remembering them).
- **Follow-ups can be lost.** Nothing checks that each finding ended up as a task, a decision or a deliberate "no action".

## Idea

### 1. A `retrospective` doc type

- Lives in `knowledge/retros/`, named `<date>-<topic>.md`.
- Sections: **What happened** (scope, the commits and items it touched), **What was missing** (one finding per row: the step, the gap, the workaround), **Follow-ups** (one bullet per finding: a task ID, a decision ID, or `no action: <why>`).
- Statuses: `open` (follow-ups not all settled) and `closed`. No `stale_after`.
- Frontmatter keys: `period` or `commits` (the range it covers). New keys go in the conventions registry first.

### 2. `factory index` checks follow-ups

- Every finding has a follow-up bullet, and each task or decision ID in one resolves (like Related entries today).
- A retro whose follow-ups are all Done or decided looks `closed`. That is a warning, like research status, because closing it is a judgement.

### 3. A `/factory-retro` skill

Follows decision-17: CLI first, freeform allowed, ends in the checks.

1. Collects the session's footprint through commands: commits since a point (`git log`), tasks created or changed (`backlog`), changes and decisions touched.
2. Asks the owner what felt slow or wrong, and adds its own findings: where it worked from examples, which checks failed first, which steps had no skill or command.
3. Writes the retro doc freeform.
4. Proposes follow-ups. The owner confirms each one, then it creates tasks with `backlog task create` (CLI) and names decisions to record. Every finding gets a follow-up or `no action`.
5. Ends in `factory index`.

## Why now

The first retrospective already changed the toolkit's direction (decision-17). Doing it again by hand would repeat the gaps it found.

## Requirements

<!-- Grilling's result goes here. -->

Open questions for grilling:

- Does the existing note move to `knowledge/retros/` as the first retrospective, or stay as research?
- When does a retro run: on request only, at the end of a change (before archive), or suggested by `factory next` after N sessions or commits?
- Do retros on product work live in the product's workspace, while findings about the toolkit go to toolkit findings (as for other product-specific follow-ups)?
- Should `/factory-retro` be user-only (`disable-model-invocation`), like upstream's orchestrators, since it creates tasks?

> [!question] Guess
> That a session's commits and board changes are enough to rebuild what happened. A session that wrote nothing (a pure discussion) leaves no trace for the skill to read.
