---
type: research
title: Store id clashes across workspaces
description: What OpenSpec and doctor do when two workspaces give one store id to different repos, and the options.
status: stable
stage: design
tags: [openspec, doctor, stores]
repos: []
stale_after: 2027-03-19
sources:
  - title: "@fission-ai/openspec 2.3.0 and this checkout's doctor, run with an isolated HOME on 2026-12-19"
    resource: https://github.com/Fission-AI/OpenSpec
  - title: How doctor resolves a referenced store
    resource: ../../openspec/specs/doctor/spec.md
---

> [!note] Decided
> The owner accepted the recommendation on 2026-12-19: [decision-19](../../backlog/decisions/decision-19%20-%20A-store-id-registered-to-a-clone-of-another-repo-fails-doctor-and-a-workspace-cannot-give-a-store-a-local-alias.md). "Today" below is before that change.

## Question

OpenSpec's store registry is machine-wide, so two workspaces can give one id to different repos (decision-14). When doctor finds an id registered to a clone of another repo, should that be an error or a warning, and should a workspace be able to use a local alias (TASK-90)?

## Findings

### The clash, reproduced

Two workspaces each list a referenced store `org-platform`, one at `acme-platform`, the other at `globex-platform`.

1. `factory doctor --yes` in the first clones `acme-platform` and registers it.
2. `factory doctor --yes` in the second warns that the clone has another origin, then reports freshness of the wrong clone ("up to date with master"), says **All good** and exits 0.
3. `openspec list --specs --store org-platform` in the second workspace then lists **acme's** spec (`acme-auth`). Nothing says it is another organisation's.
4. `openspec store register <globex clone> --id org-platform` is refused: "One checkout per store id is supported on this machine". Its fix, unregistering, breaks the first workspace.

So the second workspace's agents read the wrong requirements as context, with one warning line in doctor's output as the only sign.

### A local alias works only sometimes

- A clone with no committed `.openspec-store/store.yaml` can be registered under any id (`--id globex-org-platform` worked). OpenSpec then writes that file into the clone, untracked.
- A store whose repo commits `store.yaml` keeps that id: registering it under another is refused ("The id comes from the store's committed .openspec-store/store.yaml").

A store made with `openspec store setup` commits its id, so for exactly the stores teams publish on purpose, an alias is not possible without changing their repo.

### Options

| | Error (doctor fails) | Warning (today) |
|---|---|---|
| **No alias** | The wrong store cannot pass unnoticed. Someone in both workspaces cannot have both at once until one renames its id. | Today: easy to miss, and everything after it reads the wrong specs. |
| **With an alias** in `factory.yml` (`as: globex-platform`) | Both workspaces work on one machine, but only for stores that commit no id. Skills and docs must use the alias in `--store`. | The alias helps only those who saw the warning. |

A clone whose origin is a fork or a mirror of the listed URL also counts as "another origin" today. As an error it would block a person who works from a fork on purpose. Comparing SSH and HTTPS forms as equal, as `factory register` does, removes the most common false alarm; doctor's comparison here ignores only a trailing slash and `.git`.

> [!question] Guess
> How common real clashes are is unknown: no workspace here references a store yet. Ids such as `org-platform` or `platform` look likely to repeat.

## Recommendation

1. **Make it an error**, with both fixes named: give the store a more specific id in `factory.yml`, or register the right clone. Do not report freshness for a clone of another repo.
2. **No alias.** It fails for stores that commit their id, and adds a second name for one thing.
3. **Compare URLs the way register does**, so SSH against HTTPS is no clash. A fork is the one case the owner may want to allow: proposed as an error too, with `git:` changed to the fork's URL as its fix.
4. Say in the docs to give a store an id that names its organisation (`acme-platform`, not `org-platform`).

This changes the doctor spec, so it needs an OpenSpec change once decided.
