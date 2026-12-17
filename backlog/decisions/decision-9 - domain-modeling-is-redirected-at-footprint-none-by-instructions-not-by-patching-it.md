---
updated_date: '2026-12-17T22:29:03Z'
id: decision-9
title: >-
  domain-modeling is redirected at footprint none by instructions, not by
  patching it
date: '2026-12-14T01:18:38Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
The upstream domain-modeling skill hard-codes GLOSSARY.md and docs/adr/ at the repo root and does not read docs/agents/domain.md, so the agents/ config cannot redirect it (brownfield finding 1, TASK-17). Since TASK-8 the Claude Code adapter's session-start hook loads the workspace instructions in a registered repo, and its guard refuses new GLOSSARY.md and docs/adr/ files in a repo at footprint none, so the leak is already blocked; only the redirect was missing.

### Related

- TASK-17: the decision task
- no change: built in the instructions and the session-start hook before this repo used OpenSpec changes
- decision-17: domain-modeling is to be forked as /factory-glossary; this redirect stays until then, the guard after
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
At footprint none, the agent is told where domain-modeling's output goes: the glossary is the workspace's targets/<repo>/GLOSSARY.md, and each ADR becomes a Backlog.md decision in the workspace (backlog decision create), never a docs/adr/ file. The session-start hook says so for a repo at none, and so does the workspace CLAUDE.md template. The skill itself is used unmodified; the guard catches any write that slips.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
No fork or wrapper to keep in step with upstream. The redirect depends on the agent following instructions, with the guard as the backstop: a slip is refused, not silently written. Other adapters need their own way to deliver the same instruction and guard. If upstream domain-modeling ever reads docs/agents/domain.md, the domain doc can carry the paths instead.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
Patch the skill's paths in the adapter at install (fork-like, allowed only if upstream refuses the change); wrap it in a factory skill that resolves paths from the repos/ doc (one more skill to maintain).
<!-- SECTION:ALTERNATIVES:END -->

