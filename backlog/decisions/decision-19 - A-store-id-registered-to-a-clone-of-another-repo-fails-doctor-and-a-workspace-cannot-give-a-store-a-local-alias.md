---
id: decision-19
title: >-
  A store id registered to a clone of another repo fails doctor, and a workspace
  cannot give a store a local alias
date: '2026-12-19T20:48:21Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
OpenSpec's store registry is machine-wide, so two workspaces can give one id to different repos. Reproduced on 2026-12-19: doctor warned, said All good, and openspec then read the other organisation's specs.

### Related

- TASK-90: the decision task
- knowledge/research/store-id-clashes.md: the clash reproduced and the options compared
- decision-14: referenced stores; this settles the clash it left open
- change:referenced-store-safety: builds this decision
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
When a referenced store's id is registered to a clone whose origin is another repo, doctor fails, names both URLs and the fixes, and reports no freshness for that clone. URLs are compared as factory register does, so SSH and HTTPS forms of one repo are the same. A fork counts as another repo: list the fork's URL in git:. There is no local alias. Docs advise ids that name the organisation (acme-platform, not org-platform).
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
The wrong requirements can no longer pass as context behind a warning. Someone in two workspaces that clash cannot use both until one store's id changes; when the store's repo commits its id (.openspec-store/store.yaml), the id has to change there too.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
Keep the warning: easy to miss, and everything after it reads the wrong specs. A local alias in factory.yml: OpenSpec refuses another id for a store that commits its own, which openspec store setup does, and one thing would have two names.
<!-- SECTION:ALTERNATIVES:END -->

