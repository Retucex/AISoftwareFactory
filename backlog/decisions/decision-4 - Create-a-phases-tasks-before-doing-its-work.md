---
updated_date: '2026-12-16T19:42:15Z'
id: decision-4
title: Create a phase's tasks before doing its work
date: '2026-12-11T14:50:14Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
Work started straight from a plan in chat leaves no record of scope, dependencies or progress, and hides gaps until mid-work. Backlog.md and OpenSpec both expect the plan as tasks first (OpenSpec writes tasks.md before apply).

### Related

- no change: a working rule for agents, carried by the instructions
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
In every phase (ideation, requirements, research, design, build, test, release, operate), the tasks for that phase are created in Backlog.md, with dependencies, before any of its work starts. This holds for work on the factory itself and for work the factory drives. Tasks a phase cannot see yet (build slices before the design settles) are created as soon as the earlier phase makes them visible, and still before their work starts.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
The board shows the whole phase up front and the ready frontier is meaningful. Costs some planning time per phase; tasks found mid-work are added to the board before they are done, not after.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
Create tasks one at a time just before doing each; track only in chat or in OpenSpec tasks.md.
<!-- SECTION:ALTERNATIVES:END -->

