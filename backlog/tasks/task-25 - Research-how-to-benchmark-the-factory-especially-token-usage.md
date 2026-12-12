---
id: TASK-25
title: 'Research: how to benchmark the factory, especially token usage'
status: To Do
assignee: []
created_date: '2026-12-12T01:53:45Z'
updated_date: '2026-12-12T01:55:48Z'
labels:
  - research
dependencies: []
documentation:
  - docs/workflow.md
priority: medium
ordinal: 33000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Start with research, before measuring anything: first write down what the agent already knows (and mark it as unverified), then search online for primary sources (AI tools' official docs on usage, logging and context management; vendor and research papers; existing benchmark tools) and secondary sources (practitioner write-ups, talks, community comparisons). Cite every source in the doc's frontmatter and say which kind it is.

The factory is meant to save tokens (CLAUDE.md rule 5), but nothing measures it. Find out how to benchmark a factory run so changes to skills, prompts and workflow can be compared.

Questions: what to measure (tokens in and out per stage and per task, cache hits, subagent share, wall time, number of turns, human interventions, outcome quality so a cheaper run is not just a worse one); where the numbers come from in each AI tool (session logs, usage APIs, OpenTelemetry, tool-specific cost commands), kept stack agnostic with tool-specific parts isolated; what a repeatable benchmark looks like (a fixed reference task or slice replayed against toolkit versions, and how to handle model nondeterminism); and what existing tools or published methods can be reused instead of built.

Also: when to clear context. Measure what a long session costs against clearing (or compacting) at task or stage boundaries, given that the board and docs carry state across sessions (see knowledge/research/session-handoffs.md), and turn that into guidance on when to clear.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Research doc lists the metrics worth tracking and why, including a quality measure alongside cost
- [ ] #2 For at least the Claude Code adapter, the source of token numbers is found and tried on a real session
- [ ] #3 A repeatable benchmark method is proposed (reference task, runs, comparison across toolkit versions) or shown not worth it
- [ ] #4 Follow-up build tasks are on the board, or the doc says why none are needed
- [ ] #5 Guidance on when to clear or compact context, backed by measured runs, is proposed for docs/workflow.md
- [ ] #6 The doc opens with the agent's prior knowledge, marked as unverified, then confirms or corrects it against cited primary and secondary sources found online
<!-- AC:END -->
