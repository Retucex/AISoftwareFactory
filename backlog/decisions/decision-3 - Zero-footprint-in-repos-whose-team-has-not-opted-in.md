---
updated_date: '2026-12-16T19:42:15Z'
id: decision-3
title: Zero footprint in repos whose team has not opted in
date: '2026-12-11T01:36:20Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
Adoption is one person at a time; a lone adopter works in shared repos where teammates have not agreed to any factory files.

### Related

- no change: a principle for repos whose team has not opted in; tasks and docs carry it, not one change
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
At footprint none nothing is added to the product repo, not even ignored files: specs live in an OpenSpec store under the workspace's targets/<repo>/, skill config in targets/<repo>/agents/, groma's bundle through a .groma symlink listed in .git/info/exclude (and the AGENTS.md groma init writes is removed). Output reaches others only through their channels: code, PRs, their tracker.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
Nobody is pushed into a silo, and moving up a level is a folder move. Costs: per-machine OpenSpec store registration, a symlink workaround for groma, and adapters must inject skill config into the session context.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
A gitignored factory folder in the repo; committing factory files from day one; skipping specs and maps at footprint none.
<!-- SECTION:ALTERNATIVES:END -->

