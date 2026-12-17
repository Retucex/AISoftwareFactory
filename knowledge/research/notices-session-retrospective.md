---
type: research
title: Retrospective of the notices session (idea to slices)
description: What an agent lacked taking notices from idea through grilling and promotion to slices, and what would fix it.
status: stable
stage: research
tags: [workflow, skills, retrospective, promotion, slicing]
repos: []
stale_after: 2027-03-17
sources:
  - title: Notices idea, grilled 2026-12-17
    resource: ../ideas/notices.md
  - title: Change notices (proposal, delta specs) and slices TASK-120 to TASK-125
    resource: ../../openspec/changes/notices/proposal.md
---

## Question

In one session (2026-12-17) an agent took *notices* from a raw idea through grilling and promotion to six slices. Did the factory give it what it needed, or did it work from examples? Would factory-specific skills help?

## Findings

The work got done, but mostly by copying earlier artifacts rather than following guidance written for the step.

| Step | What was missing | How it was worked around |
|---|---|---|
| Idea doc | The template states neither the 120-character `description` limit nor the allowed statuses | `factory index` failed on the length; the statuses came from grepping conventions §4 |
| Grilling | The generic grilling skill knows neither that its result goes in the idea doc's Requirements section, nor that domain-modeling runs alongside it, nor that it starts from the living specs (workflow §2 step 2) | The agent remembered to write the doc; it added the glossary term by hand; domain-modeling never ran |
| Promotion | `/factory-promote` is planned (TASK-54), not built | Proposal and delta specs copied from `map-work-source` |
| Delta specs | No guidance that OpenSpec `--strict` warns on requirements over 500 characters | Two requirements split after validation failed |
| Slicing | The slice-task house style is written nowhere: labels (`build` or `docs` plus the change name), a "Slice of change X" description, `--doc` the delta spec, `--ref groma:` elements, dependencies | Read TASK-118 and TASK-119 and copied them |
| groma references | `groma view --plain` at the top shows only the system; element IDs needed two drill-downs and a grep | Manual |

It also turned up four problems:

- **Stale map.** `tools/factory/Factory.Cli/Work/WorkGraph.cs` and `WorkLoader.cs` are not on the toolkit's map, yet the `links` and `view` specs' `Code:` lines name `groma:workgraph` and `groma:workloader`. Nothing checks `Code:` lines, so the slice touching that code (TASK-124) has no reference to it.
- **No hook spec.** No spec covers `factory hook session-start` or `guard`, so the notices change had to put its hook requirement in the new `notices` spec.
- **Step 4 skipped.** Workflow §2 step 4 asks for each task's text to be read against its spec before publishing. The agent did it only loosely, and nothing prompted it.
- **The documented step is user-only.** Workflow §9 and the user guide name `/grill-with-docs` for shaping an idea: upstream's two-line composer that calls `grilling` and `domain-modeling`. It is `disable-model-invocation: true`, so the agent cannot start it. Asked in plain words ("grill it"), the agent loaded plain `grilling` instead, which is why domain-modeling never ran. An agent asked for a user-only step should name the command to type, not fall back to a part of it. Even run, `domain-modeling` (v1.3.1) still writes `GLOSSARY.md` and `docs/adr/` at the repo root, which this repo's rules forbid for decisions.
- **No task for the promotion.** The owner's rule is that a phase's tasks go on the board before its work. Promotion and slicing ran with no task, because nothing in the flow says to create one.

The common cause: the factory's flow lives in `docs/workflow.md`, and the skills that carry each step are generic upstream ones that don't know about it. The agent has to remember the gap between the two. The steps that went smoothly (`factory index`, `openspec validate`, `factory tasks-md`) are the ones a command enforces.

## Recommendation

- Build factory skills for the steps that today depend on the agent remembering: promotion (TASK-54, with its acceptance criteria extended), slicing (TASK-126), grilling an idea doc (TASK-127, a fork of grill-with-docs composing upstream grilling) and the glossary (TASK-132).
- Put the checked limits where the writer sees them (TASK-128), check specs' `Code:` lines against the map (TASK-129), fix the map (TASK-130), and spec the hook (TASK-131).
- Revisit the rule that factory skills exist "only where nothing upstream fits" (decision-2, workflow §8, distribution §1). Generic upstream skills that need the agent to bridge them to the factory's flow are the main source of the friction above.
