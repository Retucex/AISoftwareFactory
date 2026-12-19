---
id: decision-20
title: >-
  Doctor clones a referenced store only when a person agrees to that clone, and
  --check contacts no remote
date: '2026-12-19T20:48:22Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
Doctor clones with the machine's git credentials from a URL in factory.yml. Under --yes it did so without asking, although --yes is also how a script registers local stores; for an employer's code a clone nobody agreed to may be unacceptable. Doctor also fetched every registered clone in every mode, --check included.

### Related

- TASK-91: the decision task
- knowledge/research/cloning-referenced-stores.md: what doctor does in each mode and the options compared
- decision-14: amended, --yes no longer clones
- change:referenced-store-safety: builds this decision
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
In a terminal, without --yes or --check, doctor asks about each missing referenced store and clones it on a yes. Otherwise, --yes included, it clones nothing and prints the commands. --yes still registers local stores. --check does not fetch, so one mode contacts no remote. A team rule that forbids clones would be a clone: never key beside the store's git: in factory.yml, added only when a team needs it.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
A new teammate answers one question per referenced store instead of getting all of them from doctor --yes. Automation that needs a store runs the printed git clone itself. --check no longer says how far a clone is behind; doctor without it does.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
--yes keeps cloning: a clone can happen with nobody noticing. A flag that names the act (--clone-stores): one more option for what the printed command does. Only ever print the command: two commands per store for each teammate, with no gain over asking.
<!-- SECTION:ALTERNATIVES:END -->

