---
updated_date: '2026-12-17T22:29:03Z'
id: decision-2
title: The factory is a distribution that pins and installs its dependencies
date: '2026-12-11T01:36:20Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
The Matt Pocock skills, Backlog.md and OpenSpec already cover most stages well. The factory still has to work out of the box, so users should not assemble the pieces themselves.

### Related

- no change: the distribution's design, built before this repo used OpenSpec changes for its own work
- decision-17: supersedes the rule that upstream skills are used unmodified and factory skills fill only the gaps
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
The factory ships its own skills only for the gaps (workspaces, footprint, living specs, landscapes, registration, stores, bridges) and installs a lockfile-pinned set of upstream tools into a factory-managed folder per user. factory.yml pins the toolkit version per workspace; doctor checks and fixes the machine. Upstream skills are used unmodified and forked only if a needed change is refused.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
One thing to install and one version to report. The factory depends on upstream release cadence and must keep a lockfile and doctor working. Node is required for the npm-based CLIs.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
A full process that owns every stage (like BMAD or Spec-Kit); a thin wrapper that documents prerequisites and leaves installation to the user; vendoring or forking the upstream skills.
<!-- SECTION:ALTERNATIVES:END -->

