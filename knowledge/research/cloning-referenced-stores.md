---
type: research
title: Cloning referenced stores with the machine's git credentials
description: When doctor clones or contacts a store's remote today, and whether it should ask, only print, or never clone.
status: stable
stage: design
tags: [doctor, stores, security, employer-code]
repos: []
stale_after: 2027-03-19
sources:
  - title: How doctor clones and checks a referenced store
    resource: ../../openspec/specs/doctor/spec.md
  - title: "Employer code stays on the employer's infrastructure or local only (round 3)"
    resource: design-review-2026-12-10.md
  - title: This checkout's doctor, run with an isolated HOME on 2026-12-19
    resource: https://github.com/Retucex/AISoftwareFactory
---

> [!note] Decided
> The owner accepted the recommendation on 2026-12-19: [decision-20](../../backlog/decisions/decision-20%20-%20Doctor-clones-a-referenced-store-only-when-a-person-agrees-to-that-clone-and-check-contacts-no-remote.md). "Today" below is before that change.

## Question

Doctor clones a referenced store with whatever git credentials the machine has (decision-14). For an employer's code, may it do that without a person's say-so (TASK-91)?

## Findings

### When doctor clones today

| Run as | Store not registered | Store registered |
|---|---|---|
| `factory doctor`, in a terminal | Asks "Clone OpenSpec store `<id>` from `<url>` into `<dir>` and register it?" | Fetches |
| `factory doctor --yes` | **Clones without asking** | Fetches |
| `factory doctor --check`, or no terminal | Clones nothing; prints the `git clone` command and the one for a clone you already have | **Fetches** |

Two things the table shows:

- **`--yes` covers everything at once.** It is also how a script registers local stores, so accepting that harmless step accepts the clone.
- **Fetching is not covered by any flag.** Each run contacts the remote with the machine's credentials, even `--check`. With the remote taken away, `doctor --check` warned "git fetch from origin failed". Nothing is sent but the request, yet the remote's owner sees it.

The URL comes from the workspace's `factory.yml`, so whoever can change that file chooses what doctor contacts and what lands on each teammate's disk. The clone is data: no hook or script in it runs.

### Options

| | New teammate | Employer code | Automation |
|---|---|---|---|
| **A. Never clone under `--yes`** (ask in a terminal, print otherwise) | One extra answer per store | A person agrees to each clone | Must run the printed `git clone` itself |
| **B. Always ask**, with a flag that names the act (`--clone-stores`) | Same as A | Same as A, and a script's consent is explicit | One flag |
| **C. Only print the command** | Runs two commands per store | Strictest: doctor never contacts a new remote | Same as A |
| **D. Today** | One command for all | A clone can happen with nobody noticing | Nothing to add |

With a rule recorded per workspace, A to D need not be the same everywhere.

### Where the team's rule is recorded

`/factory-register` already asks where the workspace of an employer's repo is kept, and the repo doc records the team's other answers (`footprint`, `ai_disclosure`). A referenced store belongs to a workspace, not to a repo, so its rule belongs in `factory.yml`, which is committed, read by doctor and shared by the team. The question is asked when a workspace first lists a store with `git:`.

> [!question] Guess
> A key such as `clone: ask | never` beside each store's `git:` is enough; a team that forbids a clone on laptops would set `never`. No team has been asked.

## Recommendation

1. **Option A.** `--yes` registers local stores but does not clone; in a terminal doctor asks for each store, and otherwise it prints the command. It costs a new teammate one answer, and no code arrives unasked.
2. **Record exceptions in `factory.yml`** with the key above, only when a team needs `never`. Do not add it before one does.
3. **Say in the docs that doctor fetches**, and let `--check` skip it, so there is one mode that contacts nothing.

This changes decision-14's point 2 ("`--yes` clones") and the doctor spec, so it needs a new decision and an OpenSpec change.
