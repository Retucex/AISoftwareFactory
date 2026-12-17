---
type: research
title: Onboarding slice on TeensyPilot
description: What broke moving TeensyPilot from footprint none to full by hand, and taking a change through at full (TASK-12).
status: stable
stage: test
tags: [onboarding, footprint, workspace, openspec, backlog-md, groma]
repos: []
stale_after: 2027-03-17
sources:
  - title: TASK-12 implementation notes (this repo's backlog), 2026-12-17
    resource: ../../backlog/tasks
  - title: The earlier brownfield slice at footprint none
    resource: brownfield-slice-teensypilot.md
---

## Question

What does moving a registered repo from footprint `none` to `full` take today, with no `/factory-footprint` skill (TASK-81), and what breaks when a change then runs at `full`?

## Findings

Part 1 covers the move, done by hand on 2026-12-17. Part 2 covers a change taken through at `full`.

### Part 1: the move

The repo got `openspec/`, `GLOSSARY.md`, `docs/agents/`, `groma/` and a Backlog.md board in `backlog/`, on a branch for review. The workspace lost `targets/teensypilot/`, its store entry and the moved tasks, and its repo doc now says `footprint: full`. Afterwards, `factory doctor`, `factory index --check`, `factory map teensypilot`, `groma view` and `openspec list --specs` all passed or worked from the new places.

#### 1. Every step was a hand step

`conventions.md` §2.3 describes the move in a single sentence ("move its folders, move its tasks, change one key"). Doing it took about fifteen steps, each one needing knowledge of `RegisterCommand`:

- Copy `openspec/`, `GLOSSARY.md` and `groma/` into the repo, and leave `.openspec-store/` behind.
- Render `docs/agents/` again rather than copying it. At `full`, `domain.md` comes from `domain-repo.md`, not `domain-none.md`. The tracker doc comes from `Rendered.Tracker` with no workspace, which removes the workspace-only lines and uses the repo board's prefix. `triage-labels.md` and `standards.md` copy as they are.
- Run `backlog init` in the repo with register's flags.
- Remove the `.groma` symlink and its two lines in `.git/info/exclude`.
- Remove the store from `factory.yml`, run `openspec store unregister teensypilot`, and delete the leftover ignored `groma/.groma-state/` folder.
- Drop the `targets/` lines from `.factory/rendered`.
- Rewrite the repo doc's `footprint`, `store`, description and "How to get context" (register's `RepoDoc` text for `full`).

TASK-81 should reuse register's code for each of these: `Rendered.Tracker`, `WriteAgents`, `RepoDoc` and `AddStore` in reverse.

#### 2. Task IDs change when tasks change boards

The workspace board uses the prefix `pf`, and a new repo board defaults to `task`. To keep the numbers, PF-1 to PF-12 became TASK-1 to TASK-12. Every reference to them was rewritten: dependencies, prose, and the archived change's generated `tasks.md`. That only worked because the repo board was empty. A repo whose board already holds tasks needs a renumbering map. Nothing outside the factory referred to `PF-n` (commit messages and PR #1 were checked), so the rename broke nothing.

> [!question] Guess
> Keeping numbers and changing only the prefix is the better default. The other option, keeping `pf` as the repo's prefix, would leave a personal workspace's prefix in a team's repo.

#### 3. Archiving a change leaves its tasks' documentation links stale

Already true before the move: each slice's `documentation:` pointed at `openspec/changes/pilot2-flight-core/proposal.md`, which `openspec archive` had moved to `changes/archive/2026-12-14-pilot2-flight-core/`. The move fixed the links by hand. `factory index --check` did not notice the broken links before or after.

#### 4. The `full` domain doc points decisions at `docs/adr/`

`templates/agents/domain-repo.md` says decision records live "wherever the team keeps them (for example `docs/adr/`)". At `full`, decisions are Backlog.md decisions on the repo's board (rule 3, conventions §3). The doc should name `backlog decision list --plain` and send new decisions there. This combines with brownfield finding 1: `domain-modeling` hard-codes `docs/adr/`, and at `full` nothing redirects it.

#### 5. Moving the map skips groma's agent block

At `full`, `factory register` lets `groma init` write its block into the repo's `AGENTS.md` or `CLAUDE.md`. Moving the folder skips that step, so the repo has a map but no repo-level instructions to read it first. The workspace `CLAUDE.md` rule 14 still covers sessions that load it. Whether the move should write the block is a decision for TASK-81.

#### 6. The workspace no longer checks links into the repo

The workspace idea `pilot2-flight-core-refactor` still says `change: pilot2-flight-core`, and that change now lives in the repo. `factory index --check` reports "0 task(s) and 0 change(s) agree" and skips it without saying so. Before the move it found the change in the workspace store. At `full`, links from workspace ideas to repo changes are unchecked.

#### 7. Template skew between the release and the checkout

The workspace runs toolkit 0.2.1, but its `CLAUDE.md` and tracker doc had been refreshed from this checkout's newer templates (the fast-lane paragraph, TASK-83.6). Rendering the repo's tracker doc from the 0.2.1 templates would have dropped that paragraph, so the checkout's templates were used. A real move must use the same templates as the workspace's last `factory refresh`. `.factory/rendered` records blobs, not the toolkit version they came from.

#### 8. Stale OpenSpec stores on the machine

`openspec store list` still lists `acme-team` and `app` from earlier test runs in a scratchpad, and their folders are gone. `factory doctor` passes anyway. Tests that register stores should unregister them, and doctor could warn about a registered store whose folder is missing.

#### What worked

- Agents found every file in its new place from the repo doc alone. `factory map` read `footprint: full` and rescanned `groma/` in the repo with no other change.
- The groma config's paths are relative to the repo, so the map moved without edits.
- The four `agents/` docs had no local edits, so rendering them again lost nothing. A team that edited them would need the merge that `factory refresh` does.

### Part 2: a change at `full`

The change `clamp-stick-pulses` went through these steps: an idea doc in the workspace, an OpenSpec change in the repo's `openspec/`, one slice (TeensyPilot TASK-13) on the repo's board, tests written first and seen to fail, then PR #3.

#### 9. `factory tasks-md` read the workspace's board from a repo at `full`

Run from the repo, `tasks-md` found the repo through its registration and then loaded the workspace's `backlog/`, so it found no slices. Fixed as fast-lane TASK-114, with tests for `full` and `specs`. `full` had never been exercised outside `factory register`'s own tests.

#### 10. `factory index` refuses to run in a repo at `full`

The repo's tracker doc (rendered for `full`) says "run `factory index` from the repo root" after closing a task. `index` needs a `factory.yml`, which the repo lacks, so it fails with "no factory.yml here or above". Running it in the workspace works but checks nothing in the repo: it reports "0 task(s) and 0 change(s)". Either `index` learns to check a repo at `full` (its board, its changes, and the `change:` link from the workspace's idea, finding 6), or the doc tells agents to run it in the workspace.

#### 11. The idea stays in the workspace, the change goes to the repo

That split worked, but nothing links the two sides. The idea's `change: clamp-stick-pulses` names a change that the workspace cannot see, and the proposal names the idea only in prose (`knowledge/ideas/...` "in the workspace"), which no tool reads.

#### 12. Releasing a change takes a second PR

At `none`, `openspec archive` was a commit to the workspace. At `full` it changes the repo, so it went through its own PR (#4) after the change's PR (#3) merged. Finding 3 came up again: the archive left TASK-13's documentation link stale, and it was fixed by hand in the same PR. A team might prefer to archive on the change's branch just before merging, so one PR carries both. The workflow doc does not say which way to do it.

#### What worked at `full`

- The repo's `openspec/` behaved as a normal OpenSpec project: `openspec new change` and `openspec validate` worked with no `--store`.
- The repo's board, rendered tracker doc and `groma view` all worked from the repo root, and the slice's `groma:` reference used the repo's own element ID.

## Recommendation

Follow-ups: TASK-115 (findings 6, 10, 11), TASK-116 (finding 4), TASK-117 (finding 3), and findings 1, 2, 5 and 7 as a comment on TASK-81. Build TASK-81 from part 1's list, reusing register's renderers. Fix findings 3, 4 and 6 as fast-lane tasks or as part of TASK-81's change. Findings 6, 10 and 11 are one gap (the workspace cannot check a repo at `full`) and want one change. Settle finding 2's guess and finding 5 in TASK-81's proposal.
