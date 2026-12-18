---
updated_date: '2026-12-18T00:16:01Z'
id: decision-17
title: >-
  The factory owns the skills that carry its flow, forking upstream where one
  fits; skills use the CLI first and may write freeform
date: '2026-12-17T22:28:48Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
decision-2 limited factory skills to the gaps and kept upstream skills unmodified, forked only if a needed change was refused; distribution §6 and workflow §8 added that factory skills call factory for the actual change. The notices session (knowledge/research/notices-session-retrospective.md) showed the cost: the generic grilling, domain-modeling and to-tickets skills know nothing of the factory's flow (idea doc, living specs, Decisions line, slice house style, tasks-md), so each step rested on the agent remembering workflow.md, and steps were missed. The steps that went well were the ones a command checked. The same session wrote a proposal, delta specs, a Requirements section and a glossary entry: writing no command could do, kept honest by the checks run after it.

### Related

- decision-2: its rule that upstream skills are used unmodified and factory skills fill only the gaps is superseded here; the rest stands
- decision-9: its rejected wrapper alternative becomes the plan once domain-modeling is forked
- decision-13: forked skills are factory skills and carry a tier
- knowledge/research/notices-session-retrospective.md: the evidence
- TASK-126: /factory-slice, forked from to-tickets
- TASK-127: /factory-grill, forked from grill-with-docs
- TASK-54: /factory-promote
- TASK-132: /factory-glossary, forked from domain-modeling
- TASK-133: install leaves out forked originals
- TASK-134: pin-bump review of forked skills
- change:factory-skills: builds point 3 (factory skills ship and forked originals are left out at install); the other points are built by docs edits and the skill tasks
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
1. The factory owns the skills that carry its flow. Upstream skills are sources, not dependencies.
2. Where an upstream skill fits a step, the factory skill starts as a fork of it: a copy changed to know the factory's flow, with a provenance note (upstream skill, pinned commit, licence notice; the Pocock skills are MIT). Where none fits, it is written from scratch.
3. Upstream stays pinned in factory.lock.yml as a source. The install leaves out the upstream original of each forked skill, so two skills never compete for one request. On a pin bump, upstream's diff for each forked skill is read and what helps is taken: a review, not a sync.
4. Fork first where the flow needs factory knowledge: grill-with-docs (/factory-grill), to-tickets (/factory-slice) and domain-modeling (/factory-glossary). Compose as upstream does: /factory-grill calls upstream grilling, the generic interview loop, unmodified, and /factory-glossary, through the Skill tool. grilling, implement, tdd, code-review, diagnosing-bugs, research and writing-for-agents stay upstream until a retrospective or bench run shows friction.
5. Forks are named factory-<verb>, like every factory skill (distribution §6).
6. A fork needs no bench run proving it beats upstream; a one-trial smoke run is optional.
7. CLI first, freeform allowed. Mechanical, repeated or checkable work goes through a command (factory, backlog, openspec). Writing a command would add nothing to (an idea's Requirements, a proposal, delta specs, a glossary entry, a decision's text) may be done freeform. Freeform work always ends in the checks that apply (factory index, openspec validate --strict, factory tasks-md), and what they report is fixed before the skill says it is done. A freeform step skills keep repeating becomes a command: a backlog finding, not a judgement each skill makes.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
- The factory maintains forked skills; each pin bump of mattpocock-skills includes reading upstream's diff for them.
- The installer and adapters need to know which upstream skills are forked, to leave them out.
- decision-9's instruction-plus-guard redirect for domain-modeling can be built into /factory-glossary; the guard stays as a backstop.
- /factory routes to factory skills for forked steps instead of deferring to ask-matt for them.
- distribution §1 and §6 and workflow §8 are updated to match.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
- Keep upstream unmodified and bridge with instructions (decision-2, decision-9): the retrospective shows the bridge depends on the agent remembering it.
- Wrap upstream skills in thin factory skills that call them: two skills to keep in step, and the generic one still wins some requests.
- Fork every upstream skill now: maintenance for skills that show no friction yet.
- Keep "skills only call factory": every proposal, spec delta and glossary entry would need a command, for writing a command cannot improve.
<!-- SECTION:ALTERNATIVES:END -->

