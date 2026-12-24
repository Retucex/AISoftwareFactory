---
type: convention
title: Workflow
description: How work moves from idea to release, which skills do each step, and how tasks, maps, labels and questions work in Backlog.md.
status: draft
tags: [workflow, backlog-md, openspec, skills]
---

# Workflow

Where files live is in [conventions.md](conventions.md). This doc covers how work moves. The factory reuses the [Matt Pocock skills](../knowledge/research/matt-pocock-skills.md) for the generic steps, and owns the skills that carry its flow (§8).

## 1. Stages

Ideation, requirements, research, design, build, test, release, operate. A stage is a **label** for what kind of work something is, not a gate: work can move back and forth, and small work skips stages.

**Test, release and operate are the operator's to set.** They do it in a playbook: a `playbook.md` in their own words, linking the skills, scripts, CI jobs or docs they want used, per repo or as the workspace's default (where each lives: [conventions](conventions.md) §2.3), written by hand or with the opt-in `/factory-playbook`. See [decision-21](../backlog/decisions/decision-21%20-%20An-operator-playbook-says-what-the-factory-does-in-test-release-and-operate.md). With no playbook, the factory keeps the record and hands off the rest to the team's own tools; it deploys and monitors nothing:

- **Test:** tests as the change's specs ask (§2 step 5).
- **Release:** archiving the change (§2 step 6). Version numbers, publishing, deploying and rollback are the team's.
- **Operate:** what comes back from production enters as a task and takes the normal path. A bug fix that restores specified behaviour and a dependency bump take the fast lane (§2); retiring a feature is a change that removes its requirements; an incident's follow-ups are tasks. Monitoring, alerting and incident response are the team's.

An agent reads the playbook before testing, releasing or taking up production work, and the default above applies to any stage the playbook leaves out; it never stops only because there is no playbook. The playbook sets the freedom per action: an irreversible or outward-facing action it clearly allows needs no ask, and one it does not mention keeps the ask-first rule. It never widens a repo's footprint or overrides its team's rules; the agent names such a conflict. Where the playbook is silent on something the work needs, the agent asks and offers to add the answer, and a preference the person gives about these stages ("from now on, deploy to staging after each merge") goes into the repo's playbook in that session, or the workspace's when it is for all repos; at footprint `none` both are in the workspace. When it repeats the same playbook steps, it offers to turn them into a linked script or skill, and writes one only on a yes. The workspace `CLAUDE.md` (`templates/workspace/CLAUDE.md`) sends agents to this section.

**Tasks first.** Whatever the stage, its tasks are created in Backlog.md, with dependencies, before any of its work starts; tasks found mid-work go on the board before they are done. This applies to the factory's own work too. See decision-4.

**Promoting and slicing need no task.** They are how tasks come about, and each already leaves a record the next session finds: promotion is the idea doc's status and the change's folder, and `factory next` lists a change that has no slices yet. A task for either would say the same thing twice and go stale. When a task on the board is what asked for the change, it stays there and becomes one of its slices: label it with the change's name instead of creating a second one.

**No handoff notes.** Work that stops mid-way leaves its state where the next session already looks: what was done and what is left in the task's notes, the order as dependencies, durable rules in docs or the workspace `CLAUDE.md`, and machine paths in the repo's `knowledge/repos/` doc. A rule or preference the person gives that later sessions need goes in one of those files (or a decision) too, not only in the agent's own memory: that memory stays on one machine and in one tool, so it holds only facts about the person or the machine. A fresh session starts from the board: `factory next` lists the tasks in progress with their latest note, then the ready tasks by priority, then the changes ready to archive and those with no slices yet, and the session resumes an in-progress task unless the person says otherwise. See [the handoff research](../knowledge/research/session-handoffs.md).

**When to clear.** Start a fresh context (a new session, or `/clear` in Claude Code) at task boundaries: the board carries the state, and a smaller context keeps quality up. Always start fresh rather than resume when coming back after the prompt cache has expired (for Claude models, 5 minutes by default and 1 hour on some setups), because resuming rewrites the whole context. Do not clear in the middle of a task, and do not compact to save tokens: compaction is itself a full-context request. Compact only when one task is about to fill the window. See [the benchmarking research](../knowledge/research/benchmarking-token-usage.md).

**Findings go where they recur.** Lessons about the factory itself go to the toolkit (a retrospective in its `knowledge/retros/`, and fix tasks). Follow-ups that only matter to one product go on its workspace board.

## 2. From idea to change

1. **Idea:** an OKF doc in `knowledge/ideas/`. Backlog.md drafts are never used. *OpenSpec:* nothing yet.
2. **Requirements:** `/factory-grill` runs upstream's grilling (design-tree interview) with factory-glossary, which keeps `GLOSSARY.md` and decisions up to date as terms settle. Grilling's result is written to the idea doc (its Requirements section) before the session ends: promotion reads the doc, not the transcript. *OpenSpec:* reads the living specs the idea touches (`openspec list --specs`, `openspec show <spec>`), so the interview starts from what is already required.
3. **Promotion:** `/factory-promote` turns an accepted idea into an OpenSpec change. Its `proposal.md` has OpenSpec's sections, with to-spec's content folded in: **Why** (the problem), **What Changes** (the solution and implementation decisions), **Capabilities** (one entry per spec added or modified; the user stories become those specs' requirements and scenarios) and **Impact** (affected code and systems, testing decisions with the agreed testing seams, out of scope). See decision-7. What Changes opens with a `Decisions:` line naming the decisions the change builds (`Decisions: decision-14`, or `Decisions: none`), and each of those decisions gets `change:<name>` in its Related list (conventions §5.1); `factory index` checks both sides agree. For a new product, promotion creates the repo first. A claim that nobody checked against the code, the docs or a measurement keeps a `> [!question] Guess` callout in the idea doc, the proposal and the spec; it is checked, or kept marked, before it becomes a requirement or a task's text. *OpenSpec:* `openspec new change <name>` creates `openspec/changes/<name>/`; promotion writes its `proposal.md` and one delta `specs/<capability>/spec.md` per capability, then runs `openspec validate <name> --strict`.
4. **Slicing:** the change is split into **vertical slices** (`/factory-slice`), each one small end-to-end Backlog.md task, linked with native dependencies and labelled with the change name. Before publishing, each task's text is read against the requirements of the spec it names: a task that contradicts its spec ("behaviour unchanged" where the spec changes behaviour) is fixed first. Backlog.md is the one record of these tasks: the change's `tasks.md` is generated from them and never edited by hand (decision-8). Once the slices are published, run `factory tasks-md <change>` (add `--repo <repo>` if two stores hold a change of that name). *OpenSpec:* reads the change's delta specs (`openspec show <name>`); writes `tasks.md`, only through `factory tasks-md`.
   **Work found while slicing or building.** If it serves only this change's intent, amend the change (proposal and delta specs, `openspec validate --strict`, then new slices). If it also serves other work, or changes the intent, it becomes a change of its own, or a fast-lane task if it changes no requirement: the slice that needs it depends on its task, and the proposal's Impact names it. Either way it goes on the board before any work (§1). This follows OpenSpec's rule: update for the same work refined, start fresh when the intent changes or the scope grows into different work.
5. **Build and test:** implement builds the slices it is given, taken from the frontier (`backlog task list --ready`), with tdd at the agreed seams; code-review checks the work against the repo's standards and against the OpenSpec change. A review finding deferred to another task is written to that task (a comment, or a new task if none fits) before the reviewed task closes; nothing deferred lives only in chat. Each time a slice closes, run `factory tasks-md <change>` again so OpenSpec's tick count stays true. When a merged slice adds, moves or removes a project, module or service, run `factory map <repo>` so the repo's groma map matches the code (a map records no scan point, so nothing else tells it is stale); slices that change only code inside existing elements leave the map alone. *OpenSpec:* implement and code-review read the change (`openspec show <name>`); `factory tasks-md` rewrites `tasks.md`; `factory index` runs `openspec validate --all` in each store and names a change whose slices are all Done.
6. **Release:** run `factory tasks-md <change>` one last time, then archive the change, which merges its deltas into the living specs, and run `factory relink <change>`, which points its tasks' documentation links at the folder archiving moved it to. Archive asks before going on if a box is still unticked: a slice is still open.
   **When.** Where the change lives in the product repo (footprints `specs` and `full`), archive on the change's branch, as the last commits of the pull request that closes its last slice: one pull request then carries the code and the specs that describe it, and a rejected one leaves the specs alone. Where the change lives in the workspace (footprint `none`, or the workspace's own changes), archive once the last slice is merged. *OpenSpec:* `openspec archive <name>` merges the deltas into `openspec/specs/` and moves the change to `openspec/changes/archive/<date>-<name>/`.

7. **Operate:** a bug, an incident's follow-up, a dependency update or a retirement enters as a task and starts again from here: on the fast lane when it changes no requirement, as an idea or a change when it does. *OpenSpec:* nothing until a change is promoted.

Steps 5 to 7 are the default; a playbook can add to them or replace how testing, releasing and operating are done (§1).

**Fast lane:** a change that does not change any requirement (a fix that restores specified behaviour, a refactor, a dependency bump) gets one task and no OpenSpec change. Size does not matter; the test is "does it change a requirement?". It is applied before building each task, by the rule in the workspace `CLAUDE.md` and the tracker doc: a task that changes a requirement and carries no change-name label gets a `Q:` comment and `needs-info` instead of being built. *OpenSpec:* nothing is written; the living specs already describe the behaviour.

## 3. Big efforts: maps

An effort too big for one change gets a **map** (wayfinder): a Backlog.md parent task labelled `map`, holding the destination, decisions so far, what is not yet specified, and what is out of scope. Under it, **decision tasks** are child tasks, each typed by label (`research`, `prototype`, `grilling`, `task`) and marked for an agent or a human. Dependencies between them are native, so the frontier is:

```sh
backlog task list --parent <map-id> --ready --plain
```

A decision task is claimed by setting its assignee.

The skills reach Backlog.md through one tracker doc, [issue-tracker-backlog.md](../templates/agents/issue-tracker-backlog.md): it maps their operations (create, list, label, comment, close, and wayfinder's map, frontier, claim and resolve) to `backlog` commands. `factory register` writes a filled-in copy for each repo whose tasks live in Backlog.md. Where a team's own tracker owns status, register writes that tool's doc instead ([issue-tracker-github.md](../templates/agents/issue-tracker-github.md) for GitHub Issues): issues are created, labelled and closed there, the board holds a working copy linked to each issue being built, and the pull request closes the issue with a closing keyword. Maps stay on the repo's Backlog.md board.

## 4. Labels

Statuses stay Backlog.md's defaults: `To Do`, `In Progress`, `Done`. Everything else is a label.

| Label | Meaning | Where used |
|---|---|---|
| `ready-for-agent` | Specified well enough for an agent to finish alone | everywhere |
| `ready-for-human` | Needs a person (judgement, access, sign-off) | everywhere |
| `needs-triage` | New, not yet looked at | only where Backlog.md is the system of record |
| `needs-info` | Waiting on an answer (see §5) | only where Backlog.md is the system of record |
| `wontfix` | Rejected; set just before archiving | only where Backlog.md is the system of record |
| `map` | A map (§3) | everywhere |
| `<change-name>` | Slice of that OpenSpec change | everywhere |
| `<repo>` | Work of that registered repo, for a task that has several | a workspace's board |
| `global` | Work that belongs to no registered repo; never together with a repo's name | a workspace's board |

A board's own labels, such as `build`, are listed in its `labels:` in `backlog/config.yml`, which Backlog.md has you edit by hand. Repo names and `global` need no listing.

**A task goes on its repo's board,** whose short prefix then names the repo in every ID (`API-12`): `targets/<repo>/backlog/` in the workspace at `none` and `specs`, `backlog/` in the repo at `full` ([decision-24](../backlog/decisions/decision-24%20-%20Each-registered-repo-has-its-own-board-with-a-short-task-prefix-at-every-footprint.md)). It needs no repo label. The workspace's own board, with `TASK-<n>`, holds the rest, and there a label says whose a task is: the names of the repos when it belongs to several, or `global`. A task with neither is **unassigned**: nobody has said where it belongs. In a workspace older than these boards, a repo's earlier tasks stay on the workspace's board, labelled with its name. What other items belong to is in [conventions.md](conventions.md) §5.

**Keeping labels and changes in step.** The change-name label is the only link between a task and its change, so `factory index` checks it after the knowledge docs. Through `backlog` and `openspec` (their JSON output, never their files) it reports (1) a label that names no change, active or archived, no repo and no label of the list above (a typo or a renamed change; the nearest change name is suggested), and (2) an archived change with slice tasks not yet Done. It also runs `openspec validate --all` in each store and reports (3) each spec or change that does not validate, with its first error. It changes nothing. Plain `factory index` prints these as warnings; `factory index --check` fails on them, for CI. It names (4) each active change whose slice tasks are all Done, with the release commands; this is only a warning, even with `--check`, since a change may wait for its release. It also warns, never failing `--check`, about (5) each task that is not Done and has no acceptance criteria, with the command that adds one ([templates/task.md](../templates/task.md) says what a good one is); tasks labelled `map`, `research`, `prototype`, `grilling`, `task` or `needs-triage` are skipped, and (6) each documentation path of a task that names no file, with `factory relink <change>` when its change was archived. In a workspace with a registered repo it warns the same way about (7) each open task on the workspace's board that is unassigned, has both `global` and a repo's name, or belongs to one repo that has a board in `targets/<repo>/`. It reads the workspace's own board and store and each one in `targets/<repo>/`, and runs the same checks on the board and store of each repo at `full` whose checkout this machine has recorded, naming the repo in each line and any it had to skip. Change labels on tasks of a repo at `specs` are not checked. It also reports (8) a doc whose `change:` names no change in any of those stores, failing under `--check`. Run in a registered repo, `factory index` checks the workspace that registered it. It lives in `index`, not `doctor`, because it checks the workspace's content, as index does, while doctor checks the machine.

Backlog.md is the system of record at `full`, in personal workspaces and in the toolkit itself. Where a team's issue tracker owns status, its own triage is read through the bridge, and only `ready-for-agent` / `ready-for-human` go on the working copy.

## 5. Questions

Each kind of question has exactly one home:

| Question | Where |
|---|---|
| About one task | A task comment starting `Q:`, plus the `needs-info` label. The answer is a reply comment starting `A:`, and the label comes off. Anything lasting moves into the task description or a decision. |
| Inside a big effort | A decision task under its map (§3). |
| To people outside the workspace | A questionnaire (to-questionnaire format) sent through their channel. An OKF `question` doc tracks it privately, with `resource` linking what was sent. |

## 6. Decisions

Someone who settles a choice puts it where the people who need it will look:

| What it is | Where it goes |
|---|---|
| What the product must do, checkable from outside | A spec requirement |
| How one change does it, of interest only while building or reading that change | A bullet in its proposal (What Changes) |
| A rule people or agents follow from now on | `conventions.md` or `workflow.md`; in `CLAUDE.md` when an agent needs it in every session |
| Why one option was picked over others, when it is hard to reverse and would surprise a reader | A decision. The rule or requirement it leads to still goes in its own home above, and links the decision |
| A rule that ends | A notice |

The test in one line: if nobody would ask "why on earth this way?", it is not a decision.

**Recording one.** `backlog decision create` writes it in `backlog/decisions/` (statuses `proposed`, `accepted`, `rejected`, `superseded`). Decisions about a shared repo are also published through its team's channel. Cite the research a decision rests on by its path; once the decision is accepted, run `factory index` and set each research note it reports as looking stable to `stable` ([conventions.md](conventions.md) §4.1).

**One choice per decision.** A decision with several points looks built as soon as a change builds one of them. Split it, or give each point its own Related bullet saying what builds it ([conventions.md](conventions.md) §5.1).

**A task labelled `decision`** ends in a decision only when its answer passes the test above. Otherwise the answer goes where the table says, and the task's notes name that place. Then take the `decision` label off the task, or `factory index --review` keeps listing it as one with no decision.

**A decision and the change that builds it.** The decision holds the reasoning and the alternatives, stays in force until superseded, and can span several changes, or none. The proposal states the problem, names the decision on its `Decisions:` line and links to it instead of repeating it.

**Research that replaces research.** A new note on a topic an existing note covers makes the old one `deprecated`, with `superseded_by` naming the new note. A note found wrong with no replacement yet is `deprecated` with `superseded_by` empty, and the research to replace it goes on the board.

## 7. Pull requests

Every PR description comes from the pr skill: summary, before and after evidence, and merge danger (one- or two-way door, blast radius). It ends with the repo's AI disclosure: by default a one-line note, overridden by `ai_disclosure` in the repo doc. At `none`, a PR never links or quotes the private spec.

## 8. Skills the factory adds

The factory owns the skills that carry its flow: where an upstream skill fits a step it is forked and changed to know the flow, otherwise the skill is written from scratch. Each uses the CLI for mechanical work, may write freeform, and ends in the checks (see [distribution.md](distribution.md) §1 and §6, decision-17).

- **`factory`:** the front door; names the next command to type.
- **`factory-register`:** create the `repos/` doc, set the footprint, make the repo's board with its short, write the skills' config to `targets/<repo>/agents/` (at `none`), set up the store and the groma map, then scan it (the scanners `groma scanner discover` recommends, at the lockfile's versions: [distribution.md](distribution.md) §1). `factory register` does the map; at `none` the map is `targets/<repo>/groma/`, reached through an excluded `.groma` symlink, and the block groma adds to `AGENTS.md` or `CLAUDE.md` is undone.
- **`factory-footprint`:** move a repo between `none`, `specs` and `full`: ask who else works in it, run `factory footprint` only on a clear yes from someone who can speak for them, and say what to review and how to finish or give up the move.
- **`factory-grill`** (fork of `grill-with-docs`): grill an idea doc from the living specs it touches through upstream `grilling` and `factory-glossary`, and write the result to its Requirements section.
- **`factory-promote`:** idea to OpenSpec change (in the §2 proposal shape), creating the repo for a new product.
- **`factory-slice`** (fork of `to-tickets`): cut a change into slice tasks in the board's house style, check each against its spec, then run `factory tasks-md`.
- **`factory-glossary`** (fork of `domain-modeling`): keep the glossary and decisions current, writing them where the repo's footprint puts them.
- **`factory-retro`:** look back on the session it runs in, on request only: findings, a follow-up the person agrees for each, and the memories that belong in the workspace, written to `knowledge/retros/`.
- **`factory-landscape`:** aggregate repo maps into the team or org `architecture/`: one `system` doc per system, its relationships read through groma, text written by hand kept, and unreadable repos named and skipped.
- **`factory-playbook`:** opt-in; write or change a repo's or the workspace's `playbook.md` (§1). It reads the repo's CI, release scripts and contributing guide, says how the repo seems to test and release, then offers the common flows for each stage (its `flows.md`, naming no tool), best fit first, with "describe it yourself" and "skip". It shows the playbook before writing it, and keeps the text of stages the person did not change. `factory-register` offers it once.

## 9. What you type

The same in every AI tool; adapters only note syntax. A person starts each flow; agents work inside it.

| When | You type | What happens |
|---|---|---|
| Setting up a machine | `factory install`, then `factory doctor` (terminal) | Pinned tools installed; stores registered |
| Starting a workspace | `factory init` (terminal) | `factory.yml`, `knowledge/`, `backlog/` created |
| Not sure what's next | `/factory` | Where you are, and the next command |
| A new repo to work on | `/factory-register` | Asks about team and footprint, then registers it |
| Saying how you test, release and operate | `/factory-playbook`, or edit `playbook.md` by hand | The playbook agents follow in those stages, for one repo or the workspace |
| Shaping an idea | `/factory-grill` | Design-tree interview from the living specs; Requirements written to the idea doc, glossary and decisions updated |
| Accepting an idea | `/factory-promote` | OpenSpec change written; repo created if new |
| Splitting a change | `/factory-slice` | Vertical slices as Backlog.md tasks with dependencies, checked against the specs |
| An effort too big for one change | `/wayfinder` | Map and decision tasks |
| Building | `/implement` with the slices `/factory` names | Builds them; TDD and review run inside it |
| Incoming reports | `/triage` | Labels per §4 |
| Asking another team | `/to-questionnaire` | One focused ask to send through their channel |
| Releasing a change | `openspec archive <change>`, then `factory relink <change>` (terminal) | Deltas merged into the living specs; task links follow the archive |
| Looking back on a session | `/factory-retro`, or ask what could be improved | Findings and agreed follow-ups written to `knowledge/retros/`; tasks and decisions created |
| Team opts in further, or out | `/factory-footprint`, or `factory footprint <repo> <none\|specs\|full>` (terminal) once the team agrees; into the repo, again after the merge | Asks for the team's agreement; specs, glossary, skills' config and map moved on a branch you review; to or from `full`, the repo's board too, with every ID as it was |
| Team or org view | `/factory-landscape` | `architecture/` rebuilt from repo maps |

## 10. Parallel work

Some people run several sessions on one repo at once, in git worktrees, branches or separate clones; others do not. The factory works either way and asks for none of it ([decision-12](../backlog/decisions/decision-12%20-%20The-factory-supports-parallel-work-in-worktrees-and-branches-but-does-not-prescribe-it.md), research in [parallel-sessions-worktrees](../knowledge/research/parallel-sessions-worktrees.md)). If you do work in parallel, these are the things that collide, and some ways around them.

- **Ports and services.** Two worktrees that start the same dev server or database compete for its port. Give each its own port, or use containers when services must not share.
- **Dependency installs.** Each worktree has its own build outputs and installed dependencies, so a new one needs its setup step again. The installed release that `factory env` points to is per user, so `backlog`, `openspec` and `factory` need no setup.
- **The Backlog.md browser.** `backlog browser` listens on port 6420 by default; a second one needs `--port`.
- **Board edits on branches.** When the board lives in the repo (footprint `full`), each branch carries its own copy of the task files. Two branches that move the same task (In Progress on one, Done on the other) conflict when merged. `backlog task list` and `factory next` read only your checkout; `factory view` shows other worktrees' and branches' states as badges, so you can see a clash before the merge. At footprints `none` and `specs` the repo's board lives in the workspace repo, which a product worktree never holds, so this does not arise there.

Options, none of them required:

- **One board for all worktrees.** Set `BACKLOG_CWD` to the main checkout's path (the first line of `git worktree list --porcelain`) in a worktree's shell, and `backlog` reads and writes the main checkout's board from there. The worktree's branch then carries no board edits. This is opt-in per shell; the factory does not set it.
- **Plain git.** `git worktree add ../<repo>-<name> -b <branch>` works with any tool. Remove it with `git worktree remove` once the branch is merged.
- **Claude Code** (adapter-specific): `claude -w <name>` makes a worktree under `.claude/worktrees/<name>` on a new branch, based on the remote's default branch unless `worktree.baseRef` is `head`. Add `.claude/worktrees/` to `.gitignore`, or it shows as untracked. Gitignored files such as `.env` are copied only if listed in `.worktreeinclude`.

Merging back follows §7 and the team's own channels; nothing here changes how a branch reaches the default branch.
