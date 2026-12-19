---
updated_date: '2026-12-19T20:50:45Z'
id: decision-14
title: >-
  A referenced store is a git URL; OpenSpec's registry holds its local path, and
  doctor clones it when missing
date: '2026-12-16T18:47:48Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
factory.yml lists each OpenSpec store with an id and a path. A store from another workspace (a team or org store referenced as read-only context) has no fixed path, since each teammate clones it somewhere; an absolute path works on one machine only (TASK-10, distribution.md §3). OpenSpec already keeps a per-machine registry of store ids and folders (openspec store list), which doctor reads.

### Related

- TASK-10: the decision task
- change:referenced-stores: builds this decision
- TASK-92: slice 1, resolve through the registry
- TASK-93: slice 2, clone when missing
- TASK-94: slice 3, report freshness
- TASK-89: the machine-wide layout the stores folder is part of
- TASK-90: id clashes, settled by decision-19
- TASK-91: cloning with the machine's git credentials, settled by decision-20
- decision-18: the machine-wide layout, which keeps the stores folder
- decision-19: a clone of another repo fails doctor
- decision-20: amends point 2, --yes no longer clones
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
A referenced store is listed by id and git URL, with no path, and an optional ref:

    stores:
      - id: org-platform
        git: git@host:org/platform-workspace.git
        ref: v2      # optional; the default branch when left out

The workspace's own store and targets/<repo> stores keep path. For a store with git, doctor:
1. accepts it if OpenSpec has the id registered and the folder exists, so a clone the person already has is used as is;
2. otherwise offers to clone it into the machine-wide folder ${FACTORY_HOME:-${XDG_DATA_HOME:-~/.local/share}/factory}/stores/<id>; when declined, it names both fixes, that clone or registering a clone the person already has (openspec store register <folder> --id <id>); --yes, --check and no terminal only report (amended by decision-20: --yes used to clone);
3. registers the clone, as for any store.
Freshness is reported, never fixed: doctor fetches (not under --check, decision-20) and says how far the clone is behind its ref, and never pulls, checks out or changes the clone after cloning it.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
No new per-machine file: OpenSpec's registry is the override. A new teammate gets every referenced store from one factory doctor, answering yes for each. Referencing a store asks nothing of the team that owns it (README principle 7). Read-only context can go stale; the person pulls when doctor says so. A pinned ref lets a team hold a requirements baseline. The three questions left open here are settled: the machine-wide layout (decision-18), id clashes (decision-19) and cloning with the machine's git credentials (decision-20).
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
A per-machine override file (factory.local.yml) mapping id to path: duplicates OpenSpec's registry and gives a new teammate nothing. Doctor always clones to a fixed place: ignores clones people already have. A clone per workspace (.factory/stores/): one id would mean several folders while OpenSpec's registry is machine-wide. Doctor pulling to keep clones current: changes a person's clone without asking.
<!-- SECTION:ALTERNATIVES:END -->

