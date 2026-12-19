---
updated_date: '2026-12-19T21:04:35Z'
id: decision-1
title: Team issue tracker is the system of record when it exists
date: '2026-12-11T01:36:19Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
Adopters work in repos whose teams keep their own issue tracker. Two copies of status drift, and teammates must never be forced to adopt Backlog.md.

### Related

- change:github-issues-bridge: the first tracker, GitHub Issues: the bridges' read contract, `factory register --tracker` and the GitHub tracker doc
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
Where a team issue tracker exists (always at footprint none, and at specs if the team keeps it), it owns status. The Backlog.md task is a private working copy: it links the issue in references and holds private sub-steps. Bridges v1 are link only; agents read live status through the tracker's CLI or API.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
No sync code to maintain in v1. Agents need tracker access to read status. Triage labels other than ready-for-agent/ready-for-human apply only where Backlog.md is the system of record.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
Two-way sync between Backlog.md and the tracker; Backlog.md as the only tracker (forces adoption).
<!-- SECTION:ALTERNATIVES:END -->

