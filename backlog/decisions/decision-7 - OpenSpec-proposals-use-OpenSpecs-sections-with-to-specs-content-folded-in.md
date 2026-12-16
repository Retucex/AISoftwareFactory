---
updated_date: '2026-12-16T19:43:30Z'
id: decision-7
title: OpenSpec proposals use OpenSpec's sections with to-spec's content folded in
date: '2026-12-14T00:55:14Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
workflow.md §2 said proposal.md uses to-spec's sections (problem, solution, user stories, implementation decisions, testing decisions, out of scope). OpenSpec's spec-driven schema, its instructions command and its skills write and read Why, What Changes, Capabilities and Impact. In the TeensyPilot slice the proposal ended up with both (brownfield finding 3, TASK-15). Checked 2026-12-13: openspec validate --strict accepts any proposal headings and checks only the spec deltas, so this is a format choice, not a validation one.

### Related

- TASK-15: the decision task
- no change: sets the form of a proposal, carried by workflow.md
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
proposal.md has OpenSpec's four sections, and to-spec's content goes inside them: Why holds the problem; What Changes holds the solution and the implementation decisions; Capabilities lists one entry per spec the change adds or modifies, and the user stories become those specs' requirements and scenarios rather than proposal text; Impact holds the affected code and systems, the testing decisions with the agreed testing seams, and what is out of scope. Written once in workflow.md §2; factory-promote fills in this shape.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
OpenSpec's own tooling and skills work on factory proposals unchanged, and there is one shape to learn. to-spec cannot be used as-is to write a proposal: its sections are a checklist for what goes in the four headings. User stories live only in specs, as requirements and scenarios, so they are checked and archived into the living specs. TeensyPilot's existing proposal (pilot2-flight-core) keeps its mixed shape unless someone edits it.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
to-spec's sections plus Capabilities and Impact (what TeensyPilot did: readable, but two shapes in one file and not what OpenSpec generates); to-spec's sections only (least OpenSpec-native; the capability list is then implied by the specs folder).
<!-- SECTION:ALTERNATIVES:END -->

