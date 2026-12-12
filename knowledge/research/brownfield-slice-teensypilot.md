---
type: research
title: Brownfield slice on TeensyPilot (interim findings)
description: What broke taking TeensyPilot at footprint none from install to a sliced OpenSpec change (TASK-6.1 to 6.6).
status: draft
stage: test
tags: [brownfield, footprint, workspace, openspec, backlog-md, groma, skills]
repos: []
stale_after: 2027-03-11
sources:
  - title: TASK-6.1 to 6.6 implementation notes (this repo's backlog), 2026-12-11
    resource: ../../backlog/tasks
  - title: Grilling session transcript, Claude Code started in the TeensyPilot repo, 2026-12-11
    resource: https://github.com/Retucex/TeensyPilot
---

## Question

Can one person take an existing repo whose team has not adopted the factory (`footprint: none`) from a fresh machine to a merged PR using only the toolkit as it stands, and what breaks on the way?

The test repo is TeensyPilot (Teensy firmware plus C# tools). It is solo, so `none` is simulated. The workspace is `~/source/repos/personal-factory`, a personal one with local git only. This doc covers TASK-6.1 to 6.6, from install to a validated OpenSpec change sliced into 12 tasks. Building (6.7) has not started; TASK-6.8 finishes this doc.

## Findings

Ranked by impact. "Hand step" means a missing `factory` command or skill was done by hand.

### 1. Footprint `none` leaked into the product repo

- **The session started in the product repo**, so the workspace `CLAUDE.md` never loaded. `domain-modeling` then wrote `GLOSSARY.md` and `docs/adr/0001-*.md` at the TeensyPilot root. Both were moved to the workspace by hand (glossary to `targets/teensypilot/`, ADR to a Backlog.md decision).
- **Cause: an easy mistake with no guard.** The owner ran `/grill-with-docs` from TeensyPilot after misreading the instruction to start in the workspace. That instruction existed only in chat; no doc, skill or command says where to start, and nothing warns when a factory skill runs in a repo at `none`. The owner knows the design well, so a new adopter would make the same mistake. The rule needs to be written down and, ideally, checked.
- **`domain-modeling` does not read `docs/agents/domain.md`.** It hard-codes `GLOSSARY.md` and `docs/adr/` at the repo root. So the `agents/` config, which works for to-tickets, triage and implement, cannot redirect it. Only `CLAUDE.md` can, which makes the session's start folder load-bearing (TASK-5).
- **`groma init` writes `AGENTS.md` into the repo**, as the hands-on checks predicted. Deleting it is safe.

### 2. The session did not use the pinned toolkit

The skills came from the Claude Code plugin `mattpocock-skills 1.3.1` (claude-plugins-official). It differs from the pinned `v1.3.1` sha `24fe0ef` in 10 files (implement, tdd, to-tickets, code-review, setup-matt-pocock-skills, ...). The plugin's version number does not identify a commit. Until the Claude Code adapter (TASK-8) installs the pinned skills, the lockfile does not govern what runs.

### 3. OpenSpec and the factory disagree about two artifacts

- **Proposal sections.** [workflow.md](../../docs/workflow.md) §2 says `proposal.md` uses to-spec's sections. OpenSpec's `spec-driven` schema expects Why, What Changes, Capabilities and Impact, and Capabilities is the list its specs are checked against. The proposal ended up with to-spec's sections plus Capabilities and Impact.
- **Tasks in two places.** OpenSpec wants `tasks.md` with checkboxes that `status` and `apply` parse. The factory keeps tasks in Backlog.md. `tasks.md` had to mirror the Backlog.md IDs by hand, and the two will drift. to-tickets knows nothing about `tasks.md`.

### 4. Hand steps that need commands

- **`factory init`** (TASK-6.2): `git init`, `backlog init <name> --defaults --integration-mode none --auto-open-browser false --include-remote false`, `factory.yml`, `GLOSSARY.md`, `knowledge/{ideas,research,questions,repos}/` and `targets/` with `.gitkeep`, a workspace `CLAUDE.md`, `factory index`, `factory doctor`. `backlog init` refuses `--agent-instructions none` together with `--integration-mode none`.
- **`factory-register`** (TASK-6.3): `openspec store setup <id> --path <ws>/targets/<id> --no-init-git`, the store added to `factory.yml`, the `repos/` doc, `agents/issue-tracker.md` from the template (fill the placeholders, drop the comment), `triage-labels.md` copied from upstream, a hand-written `domain.md`, the product glossary, `.groma` in `.git/info/exclude`. `doctor`'s store registration was checked by unregistering and re-running `doctor --yes`; it works.
- **Moving skill output out of the repo** (finding 1) was manual.
- **Grilling's result** lived only in the transcript. It was copied into the idea doc by hand; nothing in the flow writes it down.

### 5. Missing or unclear conventions

- `targets/<repo>/`: the repo's own name (`TeensyPilot`) or its `repos/` doc name (`teensypilot`)? Used the kebab-case doc name everywhere.
- No `domain.md` template for footprint `none`, and no workspace `CLAUDE.md` template.
- Backlog.md decisions have no labels, so a repo's decisions are marked by a title prefix (`teensypilot: ...`), a guess.
- **Task IDs collide across boards.** The workspace's TASK-1 to 12 have the same IDs as the toolkit's TASK-1 to 12. A per-workspace `task_prefix` would fix it.

### 6. Install and environment

- Creating the phase's tasks (decision-4) needs `backlog` before the installer has run, so it was bootstrapped with `npx backlog.md@<pin>`.
- `factory env` lasts for one shell. An agent's shell does not keep env between commands, so every command needed the `eval` prefix.
- The release folder holds only the lockfile and `tools/factory`, not `docs/` or `templates/`. The workspace `CLAUDE.md` has to point at the toolkit checkout by absolute path.
- The product's own toolchain is outside the factory: PlatformIO is installed only through VS Code (`~/.platformio/penv/bin/pio`, not on `PATH`), and the C# projects target .NET Framework 4.6.1 and .NET Core 2.1 on a machine with only .NET SDK 11.

### 7. groma gave an empty map

`scanner discover` found the C# projects and two C++ files and recommended `@groma/scanner-csharp` (and the experimental C++ scanner). Without a scanner, `scan` created nothing. Installing the scanner was blocked in the agent session because the lockfile does not pin it. `.ino` sketches are not seen by any scanner.

### What worked

- `factory install`, `doctor` and `index` ran first time.
- An OpenSpec store as a workspace subfolder, used from inside the product repo with `--store`, left the repo untouched.
- The Backlog.md tracker doc was enough for slicing: parents, dependencies and `--ready` gave a correct frontier.
- Brownfield specs written only for the parts being changed (all ADDED, four capabilities) validated with `--strict`.
- Grilling produced a solid design in four rounds. Its single-recommendation format is by design.

## Recommendation

Fix in one batch after a few build slices (TeensyPilot TASK-1 to 3 in the workspace) have tested implement, tdd and code-review. Decisions to make:

1. **Session start folder:** starting in the workspace is awkward, because people work from the product repo. TASK-13 researches starting there instead and still getting the workspace context, with zero footprint. Failing that, enforce or at least check the start folder. Settles TASK-5.
2. **Skills source:** the adapter installs the pinned skills and the plugin is not used, or the lockfile pins the plugin's commit (TASK-8).
3. **Proposal format:** OpenSpec's sections with to-spec's content folded in, or the reverse, written once in workflow.md.
4. **One record of tasks:** Backlog.md with `tasks.md` generated from it, or OpenSpec's `tasks.md` with Backlog.md only for work outside changes.
5. **Domain docs at `none`:** how domain-modeling is redirected, given it ignores `agents/domain.md`.

Cheap fixes that need no decision: a `domain.md` template for `none`, a workspace `CLAUDE.md` template, `targets/<repo>` naming in conventions §2.3, a task prefix per workspace, shipping `docs/` and `templates/` in the release folder, and pinning groma scanners in the lockfile.
