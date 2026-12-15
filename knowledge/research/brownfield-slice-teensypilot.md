---
type: research
title: Brownfield slice on TeensyPilot
description: What broke taking TeensyPilot at footprint none from install to all twelve built slices (TASK-6.1 to 6.7).
status: stable
stage: test
tags: [brownfield, footprint, workspace, openspec, backlog-md, groma, skills]
repos: []
stale_after: 2027-03-11
sources:
  - title: TASK-6.1 to 6.6 implementation notes (this repo's backlog), 2026-12-11
    resource: ../../backlog/tasks
  - title: Grilling session transcript, Claude Code started in the TeensyPilot repo, 2026-12-11
    resource: https://github.com/Retucex/TeensyPilot
  - title: Build session transcript, /implement for workspace TASK-1 to 3, started in the workspace with --add-dir, 2026-12-11
    resource: https://github.com/Retucex/TeensyPilot
---

## Question

Can one person take an existing repo whose team has not adopted the factory (`footprint: none`) from a fresh machine to a merged PR using only the toolkit as it stands, and what breaks on the way?

The test repo is TeensyPilot (Teensy firmware plus C# tools). It is solo, so `none` is simulated. The workspace is `~/source/repos/personal-factory`, a personal one with local git only. This doc covers TASK-6.1 to 6.6, from install to a validated OpenSpec change sliced into 12 tasks, and the first part of 6.7: workspace TASK-1 to 3 built with `/implement` (tdd and code-review included) and committed locally on TeensyPilot's `2.0` branch. Nothing has been pushed yet and no PR exists. Findings 1 to 7 come from 6.1 to 6.6, and finding 8 from 6.7.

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

### 8. Building slices (6.7)

The session was started in the workspace with `--add-dir` for TeensyPilot. The workspace context loaded, every command used `factory env`, and nothing leaked: TeensyPilot tracks no factory files after three commits. That is live evidence for TASK-5's setup, though TASK-13 may still replace it.

- **A guess from shaping became a fact in three places.** The shaped change said Teensy's integer `map()` truncates. It rounds. The claim sits in a spec requirement title, the proposal, TASK-3 and TASK-9, and nothing marked it as unverified (CLAUDE.md rule 6 has no counterpart in the workspace or in the shaping skills). The build caught it because characterisation tests force exact values.
- **A task contradicted its spec.** TASK-2 said "behaviour unchanged" while its spec, firmware-builds, requires the flight build to drive the motors. The spec reviewer caught it. Slicing does not check a task's text against the requirements it names.
- **No coding standards to review against.** The Standards reviewer found none documented, so it fell back to its smell baseline. Registration at `none` has nowhere to record a repo's standards (or to say there are none), though `targets/<repo>/agents/` would suit.
- **Deferred review findings live only in chat.** Both reviews left items "for TASK-6" (scattered `#ifdef`s, the core reading the firmware's `config.h`, motor order in two places). Only the `map()` point was written to a task (TASK-9). The rest will be lost when the session ends.
- **Two task lists, confirmed.** Each close needed a Backlog.md edit and a hand tick in OpenSpec's `tasks.md` (finding 3).
- **Two commits per task**, one in the product repo and one in the workspace. It works, but nothing links them besides the commit message wording.

What worked here: implement → tdd → code-review ran unchanged against the Backlog.md tracker doc. Red-green characterisation tests on a brownfield seam, and the parallel Standards and Spec reviewers, both earned their keep. The agent skipped tdd and review for a commit-only task, with a stated reason.

### 9. Finishing the slices on the fixed toolkit (6.7, 2026-12-14)

After the fix batch, PF-4 to PF-12 were built in one session started in the toolkit repo, with the workspace and TeensyPilot as sibling folders. Nine slices closed, `tasks.md` regenerated after each, and the change reached 12/12 in OpenSpec. TeensyPilot tracks no factory files.

- **Old workspaces do not get template fixes.** personal-factory predates the fixes to the workspace `CLAUDE.md` (rules 3, 8, 10, closing, domain-modeling) and to the tracker, domain and triage docs, and had no `standards.md`. Each was re-rendered by hand with a placeholder-filling script. Nothing shows a workspace that it is behind (TASK-50).
- **The tracker doc ignores the workspace's task prefix.** `init` sets one (`pf`), but `register` writes `TASK-<n>` into the tracker doc (TASK-49).
- **The fixes are not released.** `next` and `tasks-md` exist only in this checkout; the workspace's `CLAUDE.md` had to point at it (TASK-52).
- **`tasks-md` replaced hand-written structure.** The first run dropped `tasks.md`'s section headings and its post-merge steps (the PR, `openspec archive`). The archive step moved to TASK-6.7's notes; nothing in the workflow says where post-merge steps live.
- **A workspace ID reached product code.** A comment cited `PF-10`. A self-check caught it before the commit; rule 5 covers only PR descriptions (TASK-51).
- **A spec number that the input cannot produce.** The setpoint scenario says 0.4°, but the stick is read in whole µs (0.09° a step). The test uses 0.36° and 0.45°, noted on PF-9. A `> [!question] Guess` on the number at shaping would have flagged it (TASK-23's rule, written after this spec).

What worked: the workspace's `factory next`, the frontier, claim, close and `tasks-md` loop ran nine times without a hand edit to the board. Red-then-green held for every fix slice. For refactor slices with no hardware, a host comparison of old and new code plus a look at the compiled float operations gave a check the owner accepted ("no need to check against hardware").

### What worked

- `factory install`, `doctor` and `index` ran first time.
- An OpenSpec store as a workspace subfolder, used from inside the product repo with `--store`, left the repo untouched.
- The Backlog.md tracker doc was enough for slicing: parents, dependencies and `--ready` gave a correct frontier.
- Brownfield specs written only for the parts being changed (all ADDED, four capabilities) validated with `--strict`.
- Grilling produced a solid design in four rounds. Its single-recommendation format is by design.

## Recommendation

Fix in one batch now that three build slices have tested implement, tdd and code-review, then finish 6.7 (the rest of the frontier, the PR and the merge) on the fixed toolkit. Decisions to make:

1. **Session start folder:** starting in the workspace is awkward, because people work from the product repo. TASK-13 researches starting there instead and still getting the workspace context, with zero footprint. Failing that, enforce or at least check the start folder. Settles TASK-5.
2. **Skills source:** the adapter installs the pinned skills and the plugin is not used, or the lockfile pins the plugin's commit (TASK-8).
3. **Proposal format:** OpenSpec's sections with to-spec's content folded in, or the reverse, written once in workflow.md.
4. **One record of tasks:** Backlog.md with `tasks.md` generated from it, or OpenSpec's `tasks.md` with Backlog.md only for work outside changes.
5. **Domain docs at `none`:** how domain-modeling is redirected, given it ignores `agents/domain.md`.

Cheap fixes that need no decision: a `domain.md` template for `none`, a workspace `CLAUDE.md` template, `targets/<repo>` naming in conventions §2.3, a task prefix per workspace, shipping `docs/` and `templates/` in the release folder, pinning groma scanners in the lockfile, a standards doc in `targets/<repo>/agents/` at registration, `> [!question] Guess` callouts in the shaping and to-spec output, a slicing check of each task against its named spec, and a rule that implement writes deferred review findings to the task they are deferred to.

## Fix tasks

| Gap | Task |
|---|---|
| Session start folder, leak at `none` (1) | TASK-13, then TASK-5 |
| Skills source (2) | TASK-8 |
| Proposal format (3) | TASK-15 |
| One record of tasks (3, 8) | TASK-16, TASK-14 |
| domain-modeling at `none` (1) | TASK-17 |
| `factory init`, workspace `CLAUDE.md` template, task prefix (4, 5) | TASK-19 |
| `factory register`, `domain.md` and standards templates, `targets/` naming (4, 5, 8) | TASK-20 |
| `docs/` and `templates/` in the release (6) | TASK-21 |
| groma scanners (7) | TASK-22 |
| Tracker doc task prefix (9) | TASK-49 |
| Refresh old workspaces from templates (9) | TASK-50 |
| No workspace IDs in product code (9) | TASK-51 |
| Release the fixes (9) | TASK-52 |
| Guess callouts, task-against-spec check, deferred review findings, grilling write-up (4, 8) | TASK-23 |

Not tasked: the per-command `factory env` prefix (the TASK-8 adapter can set the env), decision labels by title prefix (left as is until it hurts), and the product's own toolchain (outside the factory).
