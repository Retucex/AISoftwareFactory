---
type: research
title: Session handoffs
description: Does the factory need handoff notes? Tested by starting a fresh session from the board and docs alone.
status: stable
stage: research
tags: [workflow, sessions, backlog-md, handoff]
repos: []
stale_after: 2027-03-11
sources:
  - title: TASK-6 Handoff note and TASK-6.6 to 6.8 implementation notes (this repo's backlog), 2026-12-11
    resource: ../../backlog/tasks
  - title: Brownfield slice on TeensyPilot
    resource: brownfield-slice-teensypilot.md
---

## Question

Does the factory need session handoffs, or does everything already have a home in tasks, docs and commits, so that a handoff only patches gaps?

## Findings

The test: a session started cold (after `/clear`, in the toolkit repo) was given only `start task-24`, then worked out where TASK-6 stood and what comes next from the board and docs, before reading TASK-6's Handoff note.

> [!note] Contamination
> A grep for machine paths returned the note's `State:` and `Next:` lines before the comparison step. Everything below was also checked against where it can be found without the note.

Each item in the Handoff note, where a fresh session finds it, and the gap:

| Handoff item | Found without the note? | Gap and fix |
|---|---|---|
| Repo state: workspace path, change, local commits, frontier | Yes: TASK-6.7 notes (commits, frontier TASK-4), TASK-6.6 notes (change, store), the brownfield doc (workspace path). Git itself is the source for commits. | None. |
| Findings pointer | Yes: TASK-6.8 notes and the doc's Fix tasks table. | None. |
| Next-step order: TASK-13 first, fix batch before the rest of 6.7 | Only as prose (6.7 notes, the table's "TASK-13, then TASK-5"). No board dependencies, so the board showed 6.7 as ready and the fix tasks as independent. | **Gap.** Fixed with dependencies: TASK-5 and TASK-17 depend on TASK-13; TASK-6.7 depends on the whole fix batch (TASK-8, 13 to 17, 19 to 23). |
| Session-start command | Only as evidence in TASK-5's notes; [distribution.md](../../docs/distribution.md) §5 has it as a guess. | **Small gap.** Added to TASK-6.7's notes, the task that needs it. TASK-13 settles the general rule in distribution.md. |
| Scope rule: product-specific follow-ups go on the workspace board | Agent memory, which is per project folder, so a session started in the workspace does not see it. | **Gap.** It is a general rule, so it now lives in [workflow.md](../../docs/workflow.md) §1. |
| Tools: `factory env` prefix | The workspace `CLAUDE.md` has it; the toolkit `CLAUDE.md` did not, so the cold session got `command not found: backlog` and had to search. | **Gap.** Toolkit [CLAUDE.md](../../CLAUDE.md) now has a Tools section using `tools/factory/factory env`, which works from the checkout. |
| Tools: `pio` path | Only in the brownfield doc, a toolkit file, though it is a TeensyPilot fact. | **Gap.** Moved to the workspace's `knowledge/repos/teensypilot.md`. |

Nothing in the note was left without a home. The note's real value was the order, and order is what dependencies are for.

## Recommendation

No handoff mechanism, so nothing needs cleaning up. When work stops mid-way, put its state where the next session already looks (task notes, dependencies, docs, the workspace `CLAUDE.md`, the repo's `knowledge/repos/` doc). [workflow.md](../../docs/workflow.md) §1 now says this. Wrapping upstream's handoff skill or claude-handoff is not needed. TASK-6's Handoff note was replaced with a pointer here.

> [!question] Guess
> A short-lived handoff could still help for an unsaved thought at the end of a session. The rule above covers that too (write it in the task's notes), so nothing is built until a real case shows otherwise.
