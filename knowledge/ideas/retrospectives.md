---
type: idea
title: Retrospectives as a doc type and a skill
description: A retrospective doc type and a /factory-retro skill that turns a session into findings and follow-up tasks.
status: exploring
stage: requirements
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

Settled by grilling (with domain-modeling) on 2026-12-17. This replaces parts of the Idea above: there is no "What happened" section, no `period` or `commits` key, and nothing is suggested by `factory next`.

1. **Terms.** *Retrospective* and *Finding* are in `GLOSSARY.md`. Workflow §1's "findings docs" becomes retrospectives. "Retro" is fine in names (`knowledge/retros/`, `/factory-retro`), not in prose.
2. **Doc type.** `retrospective`, in `knowledge/retros/<date>-<topic>.md`, written from a new `templates/retrospective.md`. The type and its statuses go in the conventions registry first.
3. **Shape.**
   - A one-line scope under the title: what work was looked back on.
   - **Findings**: a table with columns `#`, step, gap, evidence (what showed the gap: a failed check, a copied example, a skipped step), workaround.
   - **Follow-ups**: one bullet per finding, `- F1: TASK-n`, `decision-n`, or `no action: <why>`.
4. **Status and checks.** `open` or `closed`. A retrospective is settled once every finding has a follow-up that exists; whether its tasks are Done is the board's business. `factory index` fails on a finding with no follow-up, or a follow-up ID that names nothing. It warns, without failing, on an `open` retrospective that is settled ("looks closed").
5. **What is kept.** A finding stays only if it would recur, or the owner was not told at the time. Only findings the workspace it is written in can act on go in.
6. **Toolkit findings stay local.** In the toolkit's own workspace they are ordinary findings. In any other workspace they are out of scope: the skill leaves them out of the doc and at most mentions them in one line in chat.
7. **Skill `/factory-retro`.** Started on request only; model-invocable, so a plain request loads it; never automatic and never suggested. It runs in the session it reviews, works from the transcript first, and uses commits and board changes as the record of what was done. It writes the doc freeform, creates each follow-up through `backlog task create` or `backlog decision create` only after the owner's yes, and ends in `factory index` (decision-17).
8. **No new command.** Under decision-17, a `factory` command comes later only if skills keep repeating the same steps by hand.
9. **Migration.** Once the type exists, [the notices retrospective](../research/notices-session-retrospective.md) moves to `knowledge/retros/2026-12-17-notices-session.md` in the new shape, and its citations (decision-17, TASK-126 to TASK-131, this doc) are updated. The two TeensyPilot research notes stay research.
10. **Out of scope.** A route for toolkit findings from other workspaces to reach the toolkit (bug reports, a maintainer's `CLAUDE.md` line), to revisit when other people use the toolkit. Suggesting or starting retrospectives automatically.
