---
type: retrospective
title: Notices session, idea to slices
description: What an agent lacked taking notices from idea through grilling and promotion to slices.
status: closed
stage: requirements
tags: [workflow, skills, promotion, slicing]
---

# Notices session, idea to slices

One session on 2026-12-17 that took [notices](../ideas/notices.md) from a raw idea through grilling and promotion ([change notices](../../openspec/changes/archive/2026-12-18-notices/proposal.md)) to six slices, TASK-120 to TASK-125.

## Findings

| # | Step | Gap | Evidence | Workaround |
|---|---|---|---|---|
| 1 | Idea doc | The template states neither the 120-character `description` limit nor the allowed statuses | `factory index` failed on the length | Statuses found by grepping conventions §4 |
| 2 | Grilling | The generic grilling skill does not know that its result goes in the idea doc's Requirements, that domain-modeling runs alongside, or that it starts from the living specs (workflow §2 step 2) | domain-modeling never ran | The agent remembered to write the doc, and added the glossary term by hand |
| 3 | Grilling | The documented step, `/grill-with-docs`, is user-only (`disable-model-invocation`), so asked in plain words ("grill it") the agent cannot start it | The agent loaded plain `grilling`, a part of the step, instead of naming the command to type | None |
| 4 | Grilling | `domain-modeling` (v1.3.1) writes `GLOSSARY.md` and `docs/adr/` at the repo root, which this repo forbids for decisions | Read in the skill's text | Not run |
| 5 | Promotion | No skill for the step | Proposal and delta specs copied from `map-work-source` | Copied example |
| 6 | Delta specs | No guidance that OpenSpec `--strict` warns on requirements over 500 characters | Validation failed | Two requirements split |
| 7 | Slicing | The house style of a slice task is written nowhere: labels, "Slice of change X", `--doc`, `--ref groma:`, dependencies | TASK-118 and TASK-119 read and copied | Copied example |
| 8 | Slicing | `groma view --plain` at the top shows only the system, and nothing says how to reach element IDs | Two drill-downs and a grep | Manual search |
| 9 | Slicing | The toolkit's map is stale: `WorkGraph.cs` and `WorkLoader.cs` are not on it | No element to name in TASK-124 | TASK-124 has no reference to that code |
| 10 | Slicing | Nothing checks specs' `Code:` lines against the map | The `links` and `view` specs name `groma:workgraph` and `groma:workloader`, which do not exist | None |
| 11 | Slicing | Workflow §2 step 4 asks for each task's text to be read against its spec, and nothing prompts it | Done only loosely | None |
| 12 | Promotion, slicing | Nothing in the flow says to put these phases on the board before working on them | Both ran with no task | None |
| 13 | Delta specs | No spec covers `factory hook session-start` or `guard` | No spec to modify | The hook requirement went in the new `notices` spec |
| 14 | Whole flow | The flow lives in `docs/workflow.md`, while the skills that carry each step are generic upstream ones that do not know it | The steps that went smoothly (`factory index`, `openspec validate`, `factory tasks-md`) are the ones a command enforces | The agent bridged the two from memory |

## Follow-ups

- F1: TASK-128
- F2: TASK-127
- F3: TASK-127
- F4: TASK-132
- F5: TASK-54
- F6: TASK-54
- F7: TASK-126
- F8: TASK-126
- F9: TASK-130
- F10: TASK-129
- F11: TASK-126
- F12: TASK-154
- F13: TASK-131
- F14: decision-17
