---
updated_date: '2026-12-16T19:42:16Z'
id: decision-10
title: writing-for-agents is the house rule for agent-facing text
date: '2026-12-14T03:30:03Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
The factory adopted mattpocock-skills writing-for-agents for writing its own skills (knowledge/research/matt-pocock-skills.md). TASK-26 checked every agent-facing factory file against it (knowledge/research/writing-for-agents.md): the gaps are a few lines, and the reference-task bench shows one sentence of wording can move pass^k from 0 to 1, so wording is worth governing.

### Related

- no change: sets how agent-facing text is written, carried by conventions §7
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
Agent-facing text (skills, CLAUDE.md files and their templates, the agents/ docs, hook output, prompts and subagent definitions) follows writing-for-agents at the pinned version. The rule lives in docs/conventions.md as a short section that points at the pinned skill instead of copying it; this repo's CLAUDE.md reaches it through rule 3. Factory skills follow its SKILL-MECHANICS: user-invoked, with /factory as the router. Changes made under it are small, measured edits (the reference-task bench where a task covers them), never a restyle.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
One reference for reviewing agent-facing changes; the skill's terms (context pointer, leading word, single source of truth, no-op) become review vocabulary. The rule depends on an upstream skill: a pin bump that changes the skill is reviewed like any other upstream change. Human-only docs (README, user guide, distribution, benchmarks) are not bound by it.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
Write the factory's own style guide (duplicates upstream and drifts); keep the skill only for writing skills, as before (leaves CLAUDE.md templates and hook output unguided, where the bench shows wording matters most).
<!-- SECTION:ALTERNATIVES:END -->

