---
type: convention
title: Markdown and frontmatter conventions
description: Where factory files live at each footprint, which tool owns which artefact, and the OKF frontmatter key registry.
status: draft
tags: [conventions, okf, openspec, backlog-md]
---

# Markdown and frontmatter conventions (v3)

The factory is a distribution: it assembles proven tools and fills the gaps between them, instead of inventing its own formats.

- **[OpenSpec](https://github.com/Fission-AI/OpenSpec)** owns *what and why*: specs, change proposals, delta requirements, design notes.
- **[Backlog.md](https://github.com/MrLesk/Backlog.md)** owns *status and flow* where no team issue tracker does: tasks, decisions, milestones and the board.
- **OKF (Open Knowledge Format)** is the file format for everything the factory adds on top: ideas, research, questions, repos, and the landscape.
- **[groma.md](https://github.com/MrLesk/groma.md)** (optional, on trial) maps one repo's architecture.

How work moves between them, and which skills do it, is in [workflow.md](workflow.md). How the factory is installed and kept up to date is in [distribution.md](distribution.md). Terms are defined in the [glossary](../GLOSSARY.md). The decisions behind this doc are in the [design review](../knowledge/research/design-review-2026-12-10.md).

## 1. Core rules

1. **One owner per artefact.** Each kind of document has exactly one home (§3). Never keep a second copy of a status, a requirement or a decision somewhere else; link to it.
2. **One system of record per item.** Where a team's issue tracker exists for a repo (always at `none`, and at `specs` if the team keeps it), that tracker owns status. The Backlog.md task is a private working copy: it links the issue in `references` and holds private sub-steps.
3. **Frontmatter first, body second.** Every factory doc has a one-line `description`. Agents triage from frontmatter, `knowledge/index.md` and tool CLIs, and open a body only when they need it.
4. **Use the tools' CLIs, not their files.** Agents query and change Backlog.md, OpenSpec and groma through their commands (plain or JSON output), never by hand-editing their files. The few reads that no command can give are listed in §5.2, with the one write no command can make.
5. **Flat, short frontmatter.** No nested maps in factory types, except OKF `sources`. Lowercase values, ISO dates.
6. **Relative markdown links only.** No wiki-links, so links work in Obsidian, on Git hosts and for agents alike.
7. **One subject per file.** If a body passes about 150 lines, split it and link the parts.

## 2. Where things live

### 2.1 The adoption rule

People adopt the factory one at a time: one engineer on personal work, then the same engineer at work while teammates carry on as before, then their team, then more teams. Every step must be painless, for greenfield and brownfield code, and **nobody who has not adopted the factory is pushed into a silo**:

1. **Zero footprint by default.** The factory never adds files to a repo whose team has not opted in. Not even ignored ones: anything local goes in `.git/info/exclude`, which is never committed.
2. **Output goes through the team's normal channels.** Code, branches, pull requests, PR descriptions, the team's issue tracker and docs.
3. **Working copies stay private.** At `none`, specs are private and partial; when the team moves up a level, it picks what to keep as a seed. Decisions about shared code are published through the team's channel (a PR or their own ADR folder). A question to another team is asked through that team's channel; the factory only tracks it.
4. **Moving up a level is a move, not a migration.** The same files work at every level; adopting more means moving folders and changing one key.

### 2.2 Three places

| Place | What it is | Example |
|---|---|---|
| **Toolkit** | This repo, shipped as a distribution. Workspaces install it. It is also a workspace for its own development (`footprint: full`), but never holds other projects' work. | `AISoftwareFactory` |
| **Workspace** | Where ideas, research, questions, and any specs, tasks or maps kept outside a product repo live. Personal, team or org. | `my-factory` (private), `payments-factory` |
| **Product repo** | Code. Hosts factory files only if its team has chosen to. | `billing-api` |

Each repo is registered in **exactly one** workspace: the widest one that works on it. A workspace about an employer's code stays on the employer's infrastructure, or local only; requirements gathering always asks about this.

### 2.3 Workspace layout

```text
workspace/
  factory.yml         kind (personal, team, org), toolkit version, tiers: (§4.4), stores: its own
                      (path .), targets/ ones and referenced ones
  GLOSSARY.md         the workspace's own terms
  playbook.md         optional: the default playbook for all its repos (below)
  .factory/renumbered what earlier versions of `factory footprint` renumbered; archived changes keep the old
                      numbers (only in a workspace that had such a move)
  .factory/rendered   last render of each template-made file, the base `factory refresh` merges against
  .factory/moves/<repo>  a move into the repo that waits for its merge; `factory footprint` writes and deletes it
  knowledge/
    index.md          rebuilt by `factory index`, never by hand
    ideas/  research/  questions/  retros/  notices/
    repos/            type: repo, one per registered repo
  architecture/       landscape: systems, interfaces (team and org workspaces)
  backlog/            the workspace's own Backlog.md board: tasks, maps and decisions of no repo, of
                      several, or whose repo is not known yet (`TASK-<n>`)
  openspec/           the workspace's own store: shared requirements and global
                      changes (a personal workspace gets it with its first one)
  targets/<repo>/     for a repo with footprint none, everything; with specs, only backlog/:
    backlog/            that repo's own board: its tasks, maps and decisions (`<SHORT>-<n>`)
    .openspec-store/    makes it an OpenSpec store (used with --store <id>)
    openspec/           that repo's specs
    GLOSSARY.md         that repo's product terms
    agents/             tracker, triage-label, domain and standards docs for the skills,
                        and the repo's playbook.md (optional)
    groma/              that repo's architecture map
```

A repo's **name** is its folder name in lowercase kebab-case (`TeensyPilot` → `teensypilot`) unless registration chose another. The same name is its `repos/` doc, its `targets/` folder, its OpenSpec store id and its label on the workspace's board. `factory register` writes the first three.

A repo's **short** is the task prefix of its own board, so that an ID names its repo: 1 to 5 letters, different from every other board's in the workspace, and never `TASK`, which is the workspace's ([decision-24](../backlog/decisions/decision-24%20-%20Each-registered-repo-has-its-own-board-with-a-short-task-prefix-at-every-footprint.md)). By default it is the initials of a name with several words (`TeensyPilot` → `TP`), else the first 5 letters (`firmware` → `FIRMW`). A board that exists keeps its prefix, whatever it is.

A folder is **in** a registered repo when its `origin` URL is the `resource` of that repo's doc, in a workspace listed on the machine (the SSH and HTTPS forms are equal). A git repo with no `origin` is matched by its checkout as recorded on this machine, worktrees included ([decision-23](../backlog/decisions/decision-23%20-%20Outside-any-repo-a-command-or-session-works-in-the-workspace-its-folder-resolves-to-and-may-write-there.md)). When its folder moves, `factory register <path> --name <repo>` records the new path; once it has an `origin`, set `resource` in its doc. Hooks, the guard and commands all use this one lookup.

Each `repos/` doc says where that repo's factory files live, with one key:

| `footprint` | Specs and glossary | Tasks | Map (`groma/`) | Typical moment |
|---|---|---|---|---|
| `none` | workspace `targets/<repo>/` (a store) | workspace `targets/<repo>/backlog/`, or the team's issue tracker | workspace `targets/<repo>/`, through an excluded `.groma` symlink; with `map: none` (§4), no map and no symlink | Lone adopter in a shared repo |
| `specs` | in the repo | workspace `targets/<repo>/backlog/`, or the team's issue tracker | in the repo | Team keeps specs and the map next to the code |
| `full` | in the repo | in the repo | in the repo | Team uses the factory day to day; every solo or greenfield repo |

**Playbook.** A `playbook.md` says in the operator's own words what the factory does in test, release and operate, linking any skills, scripts, CI jobs or docs ([decision-21](../backlog/decisions/decision-21%20-%20An-operator-playbook-says-what-the-factory-does-in-test-release-and-operate.md)). It has no frontmatter and no schema, and no command parses it. A repo's lives beside the skills' config: `targets/<repo>/agents/playbook.md` at `none`, `docs/agents/playbook.md` in the repo at `specs` and `full`. One at the workspace root is the default for all repos; where the two differ on a point, the repo's wins. Agents read both before testing, releasing or taking up production work (the workspace `CLAUDE.md` rule; workflow §1).

Agents always resolve paths through the `repos/` doc, so a repo can move to another footprint: `factory footprint <repo> <none|specs|full>` moves its files, updates the repo doc and the stores, and leaves the edits uncommitted, in the product repo on a new branch. Files that leave the repo do so at once. Files that enter it take effect after the merge: until the command is run again, the repo doc and the workspace's copies stay as they are, and hold. How to run it: [user-guide.md](user-guide.md) §3.

Verified behaviour (OpenSpec stores as subfolders, groma through a symlink) is in [hands-on checks](../knowledge/research/tool-hands-on-checks.md).

### 2.4 The adoption path

| Level | Setup | What others see |
|---|---|---|
| **Solo, personal** | One repo that is both workspace and product (`footprint: full`). | Nobody else involved. |
| **One adopter at work** | A private personal workspace; shared repos registered with `footprint: none`. | Normal branches and PRs with good descriptions. Nothing else changes. |
| **Whole team** | A team workspace (or the personal one, promoted and shared); team repos move to `specs` or `full`. Personal workspaces keep personal notes and link to the team one. | The team's repos gain `openspec/` and maybe `backlog/`; other teams still see only PRs. |
| **Many teams** | Each team keeps its own workspace; an org workspace adds the landscape and shared requirements. Every team or org workspace's `openspec/` is a store that repos reference as read-only context. Non-adopting teams' repos are registered with `footprint: none`, so they appear in the landscape from scans alone. | Non-adopting teams collaborate exactly as before. |

### 2.5 Greenfield and brownfield

- **Greenfield:** promoting the idea creates the repo (`footprint: full`), registers it, and opens the first OpenSpec change inside it.
- **Brownfield:** the factory registers the existing repo (`footprint: none` unless the team agrees otherwise), scans it with groma, and links existing docs, issues and ADRs by URL in `resource` fields instead of importing them. Specs are written only for the parts being changed, so coverage grows with the work.

### 2.6 Adapters and bridges

- An **adapter** (`adapters/<tool>/`) makes the toolkit run on one AI tool or stack: installing skills, getting the workspace context into a session. See [distribution.md](distribution.md).
- A **bridge** (a class in the factory CLI) connects the factory to a team's own issue tracker or wiki. Bridges v1 are **link only**: the task holds the issue URL in `references`, and agents read live status through that tracker's CLI or API. Nothing is synced. `factory issue <url>` reads through the bridge the URL belongs to and prints an issue or pull request as JSON in the same fields for every tool; the contract and how to add a tool are in [bridges.md](bridges.md). GitHub Issues is the first.
- A repo's **tracker** is the tool that owns the status of its work: Backlog.md unless its repo doc names another (`tracker:`, §4), which `factory register --tracker <tool>` sets at `none` and `specs`. The skills reach it through its tracker doc, filled in from `templates/agents/issue-tracker-<tool>.md`.

## 3. Who owns what

| Stage | Artefact | Owner | Where |
|---|---|---|---|
| Ideation | Idea | factory (OKF) | `knowledge/ideas/` (never Backlog.md drafts) |
| Requirements | Requirements and scenarios | OpenSpec | `openspec/` in the repo, or `targets/<repo>/` (§2.3) |
| Requirements | Shared constraints (APIs, compliance) | OpenSpec, in a team or org store | that workspace's `openspec/` |
| Research | Research note | factory (OKF) | `knowledge/research/` |
| Any | Retrospective | factory (OKF) | `knowledge/retros/` |
| Any | Notice (temporary instruction) | factory (OKF) | `knowledge/notices/` |
| Any | Ask sent to people outside the workspace | factory (OKF), tracking only | `knowledge/questions/` |
| Any | Open question inside an effort | Backlog.md decision task | `backlog/` |
| Design | Design for one change | OpenSpec | `openspec/changes/<name>/design.md` |
| Design | Architecture map of one repo | groma.md (trial) | `groma/` in the repo, or `targets/<repo>/groma/` |
| Design | Team and org landscape | factory (OKF) | `architecture/`, see [org architecture](../knowledge/research/org-architecture.md) |
| Design | Decision (ADR) | Backlog.md (`backlog decision`) | `backlog/decisions/`, never `docs/adr/` |
| Any | Product terms | factory | `GLOSSARY.md` next to the product's `openspec/` |
| Build, test, release, operate | Work and its status | team issue tracker if any, else Backlog.md | `backlog/` |

## 4. Frontmatter key registry (OKF)

OKF requires only `type`; unknown keys are kept. Factory docs use these keys and nothing more. A new key is added here before it is used.

| Key | Types | Values | Purpose |
|---|---|---|---|
| `type` | all | `idea`, `research`, `retrospective`, `notice`, `question`, `repo`, `system`, `interface` | OKF required field |
| `title` | all | short text | Human name |
| `description` | all; optional on a notice | one line, ≤ 120 chars | What agents read instead of the body |
| `status` | all | per type, below | Filtering |
| `stage` | all but repo | `ideation`, `requirements`, `research`, `design`, `build`, `test`, `release`, `operate` | What kind of work; a label, not a gate |
| `priority` | idea, question | `high`, `medium`, `low` | Same words Backlog.md uses |
| `tags` | all | list | OKF core field |
| `repos` | idea, research, question, notice | list of `repos/` doc names | Which product repos it targets or reads; on a notice, the only repos it applies in (empty: all). Empty or missing: the doc is global (§5) |
| `resource` | any | URL or relative path | The thing itself: repo URL, issue, sent ask, contract file |
| `footprint` | repo | `none`, `specs`, `full` | Where that repo's factory files live (§2.3) |
| `store` | repo | OpenSpec store id | Store holding its specs at `none` |
| `map` | repo | `none` | The repo has no groma map on purpose (`factory register --no-map`), so `factory map` with no repo skips it and `factory index` does not warn; `factory map <repo>` sets one up and drops the key. Absent: it has a map, or should |
| `tracker` | repo | a tool with a `templates/agents/issue-tracker-<tool>.md`, such as `github` | The team's issue tracker that owns the status of its work (§2.6); absent: Backlog.md |
| `tracker_project` | repo | `<host>/<owner>/<repo>` | The project in `tracker` that holds the issues |
| `ai_disclosure` | repo | one line | Overrides the default PR note; a team that forbids AI work is never worked on |
| `change` | any | OpenSpec change name | Link to the spec side |
| `tasks` | any | list of Backlog.md task IDs | Link to the work side |
| `stale_after` | research | `YYYY-MM-DD` | When findings need re-checking |
| `superseded_by` | research | relative path | The note that replaces a `deprecated` one; empty while that research is not done yet |
| `sources` | research | OKF source list | Provenance (the one allowed nested key) |
| `until` | notice | a task ID, or `change:<name>` | What ends it: the task is Done, or the change is archived (§4.3) |
| `expires` | notice | `YYYY-MM-DD` | The last day it applies (§4.3) |
| `answer` | question | one line | Lets blocked work resume without reading the body |
| `team`, `domain` | repo, system, any optional | short slugs | Only when a project has teams or domains |
| `owner` | interface | `system` doc name | Who provides it |
| `consumers` | interface | list of `system` doc names | Who uses it |
| `kind` | interface | `http`, `event`, `schema`, ... | What sort of interface |
| `version` | interface | text | Contract version |

Statuses, per type:

- **idea:** `new`, `exploring`, `promoted` (became an OpenSpec change), `dropped`
- **research:** OKF's own `draft`, `stable`, `deprecated` (when each applies: §4.1)
- **retrospective:** `open`, `closed`
- **notice:** `active`, `inactive` (an ended one is inactive whatever its file says: §4.3)
- **question:** `open`, `answered`, `moot`
- **repo:** `active`, `archived`
- **system, interface:** `planned`, `live`, `retired`

Identity and links follow OKF: a doc's ID is its path without `.md` (`ideas/offline-mode`), file names are kebab-case (a retrospective's starts with its date, `2026-12-10-<topic>.md`), and body links are relative markdown links. No numeric IDs, so parallel agents cannot collide.

Bodies use fixed H2 headings so an agent can pull one section:

| Type | Sections |
|---|---|
| idea | Problem, Idea, Why now |
| research | Question, Findings, Recommendation (sources go in frontmatter) |
| retrospective | Findings, Follow-ups (under the title, one line says what work it looks back on) |
| notice | none: the whole body is the instruction, written as §7 says |
| question | Question, Context, Answer |
| repo | What it is, Owner and contacts, How to get context |
| system | none fixed: `/factory-landscape` writes Uses and Used by as H3s between its `landscape:begin` and `landscape:end` comments, and everything outside them is yours |

Templates are in `templates/`. Tasks have one too, [`templates/task.md`](../templates/task.md): a guide to the fields of `backlog task create`, not a file to copy, since Backlog.md writes the task file.

### 4.1 Research status

A research note's status says whether its findings can be relied on:

- **`draft`**: new, or not yet relied on. Every note starts here.
- **`stable`**: relied on. A note cited by decisions is stable once every one of them is `accepted` (`rejected` and `superseded` decisions no longer count). A note no decision cites is stable once every task citing it is done.
- **`deprecated`**: replaced. `superseded_by` names the note that replaces it, relative to this one; left empty, the replacement research is not done yet.

`stale_after` is separate from status: past that date, a `stable` or `draft` note's findings are re-checked, then the date moves on or the note is deprecated.

A note is cited by a decision or task whose text holds its path (`knowledge/research/<name>.md`, as a link, a reference or plain text), and by each task in its own `tasks` key. `factory index` reads these links where they already are and warns when a status no longer matches them: a `draft` that looks stable, a note past or missing `stale_after`, a `deprecated` note with no `superseded_by`, or `superseded_by` on a live note. The warnings never fail `--check`, because the status change is a judgement; `factory next` shows how many there are. Whoever records a decision, closes a task or writes a replacement note settles them.

`factory index` enforces this section: it checks every doc in `knowledge/` and `architecture/` (keys allowed for the type, required `type`, `description` (but on a notice, which needs a `title` and a body) and `status`, values from the lists above, kebab-case file names, the folder each type lives in) and, only when all pass, rebuilds `knowledge/index.md` from their frontmatter. `factory index --check` changes nothing and also fails when the index is out of date, for CI. Both also check that task labels and OpenSpec changes agree ([workflow.md](workflow.md) §4). Its tables live in [`Registry.cs`](../tools/factory/Factory.Cli/Okf/Registry.cs); change it with this section.

### 4.2 Retrospective follow-ups

Each finding in a retrospective's Findings table has a number, and each number has a bullet under Follow-ups: `- F<n>: ` then a task ID, a decision ID (either may be a link, and a note may follow it) or `no action: <why>`. `factory index` fails, with or without `--check`, on a finding with no follow-up, a follow-up of any other form, and a task or decision ID that names nothing in the workspace.

A retrospective is **settled** once every finding has a follow-up that exists. Index warns, never failing, when a settled one is still `open`: set `status: closed`. Whether its tasks are Done is the board's business and does not count.

### 4.3 Notices

A notice is a short, temporary instruction in `knowledge/notices/`. Its **effective status** is `active` only when its `status` is `active`, its `until` task is not Done, its `until` change is not archived and its `expires` day has not passed (days are UTC). Otherwise it is `inactive`, with a reason: switched off, task done, change archived or expired. With neither key it stays active until its `status` changes. An `until` that names no task or change in the workspace leaves it active, and `factory index` fails, with or without `--check`, until it is fixed. An archived task counts as missing: it can never be Done.

Every session loads every active notice, so index warns, never failing, about a body over 300 characters, more than 10 active notices, and each inactive one (safe to delete; index deletes nothing). `--review` never lists a notice as uncited.

`until` is also a link: `factory links` and `factory view` show the notice under the task or change it names, and that item under the notice.

`factory notices` prints the active ones that apply where it runs: in a registered repo, those whose `repos` is empty or names that repo; in the workspace, all of them, each narrowed one labelled with its repos.

### 4.4 Model tiers

Factory text never names a model ([decision-13](../backlog/decisions/decision-13%20-%20Factory-text-asks-for-a-model-tier-never-a-model-each-adapter-maps-tiers-to-models.md)). A factory skill or subagent definition that wants a model other than the session's asks for a tier, with one key in its frontmatter:

| Key | Where | Values | Purpose |
|---|---|---|---|
| `tier` | a factory skill's `SKILL.md`, a factory subagent definition (`skills/agents/*.md`) | `fast`, `default`, `deep` | What kind of model the work needs; left out, it is `default` |

- **`fast`**: cheap, quick work such as searching, summarizing, mechanical edits.
- **`default`**: the session's own model.
- **`deep`**: hard reasoning such as design and review.

A tier is a hint. It never changes the model a person chose for their session, and nothing fails when a tool cannot honor it. Each adapter maps `fast` and `deep` to its tool's models and says where it can apply them ([Claude Code's](../adapters/claude-code/README.md)). Never add a `model` key to a factory definition: the adapter writes it, in the installed copy only. Measure a step on the tier first ([benchmarks.md](benchmarks.md) §4.6).

A workspace changes the mapping in its `factory.yml`, per AI tool, since a model name belongs to one tool:

```yaml
tiers:
  claude-code:          # the adapter's name
    fast: <model>       # a name or alias the tool knows; a tier left out keeps the adapter's model
    deep: <model>
```

`default` cannot be mapped.

> [!question] Guess
> The skills are installed once per machine, so the **default workspace** (the first in the machine's list) sets the mapping for all of them. The adapter and `doctor` warn about another listed workspace that maps tiers differently.

## 5. Boards

The board is **Backlog.md's own board** (terminal and web UI), with its default statuses `To Do`, `In Progress`, `Done`. Triage and agent-readiness are labels, not statuses (see [workflow.md](workflow.md)). For Obsidian, `boards/work.base` is a Bases view over `backlog/` tasks plus open factory questions, read from frontmatter, so it never drifts. It is only a view: Backlog.md and factory frontmatter stay the source of truth. It relies on tasks carrying `status` (`To Do`, `In Progress`, `Done`) and lowercase `priority`, verified on Backlog.md 1.57.4 (2026-12-10); recheck when that pin changes. Keep notes about the view here, not in the file: Obsidian drops comments when it saves a `.base` file. Do not use `boards/work.base` to edit task properties: Obsidian would write Backlog.md's task files directly, which §1 rule 4 rules out. Change a task with `backlog task edit`.

**What an item belongs to.** Each item belongs to one or more registered repos, or to none of them: then it is **global**.

| Item | Belongs to | Global when |
|---|---|---|
| Task on the workspace's board | each repo whose name it has as a label | it has the label `global` and no repo's; with neither it is unassigned, and `factory index` warns ([workflow.md](workflow.md) §4) |
| Knowledge doc | the repos its `repos` names; a repo doc, its own repo | `repos` is empty or missing |
| Decision on the workspace's board | the repo whose name and a colon start its title (`api: Paging uses cursors`), in any case | any other title |
| Change or spec | the repo whose store (`targets/<repo>/`) or checkout holds it | it is in the workspace's own `openspec/` |

A task or decision on a repo's own board (`targets/<repo>/backlog/` at `none` and `specs`, in the repo at `full`) belongs to that repo. Only tasks can be unassigned: a doc with a forgotten `repos`, or a decision with a mistyped prefix, looks global. The code for this is [`ItemOwners.cs`](../tools/factory/Factory.Cli/ItemOwners.cs); change it with this table.

### 5.1 Links between items

`factory links` and `factory view` join items through data their owning tools already hold (labels, dependencies, `references`, `tasks:`, `change:`, spec deltas, `sources:`). Five links need a fixed form, set here.

**Decision to tasks, changes and docs.** A decision lists what it relates to in a Related list: a `### Related` heading at the end of its Context section, followed by bullets. Write it with `backlog decision edit <id> --context` (the whole Context, list included), since that command writes only Context, Decision, Consequences and Alternatives. Each bullet starts with one item as `factory links` takes it, and the rest of the line is a note:

```markdown
### Related

- TASK-31: the research task
- change:add-imu
- knowledge/research/parallel-sessions-worktrees.md
- [TASK-56](../tasks/task-56%20-%20links.md): a link works too; its text names the item
```

An item can be a task ID, a decision ID, `change:<name>`, `spec:<id>`, a knowledge doc path, a repo name or a `groma:` reference. On a repo's own board an ID, and a `groma:` reference that names no repo, mean that repo's. In the workspace's docs and decisions a task ID means the task on the workspace's board, or else the one on a board in `targets/`; a repo's decision is written with the repo ("api's decision-1"), since every board counts its own. `factory links` reads the list from `backlog decision view <id> --json`, shows the items under the decision, and shows the decision under each item. An entry that names nothing in the workspace is shown as a reference.

> [!note]
> TASK-59 asked for a top-level `## Related` section. `backlog decision edit` cannot write one, so the list goes at the end of Context instead. The reader accepts a Related heading at any level anywhere in the body, so a top-level section keeps working if Backlog.md adds one.

**Change to the decisions it builds.** A decision and the change that builds it name each other. The decision's Related list has `change:<name>`. The change's `proposal.md` opens its What Changes section with a `Decisions:` line naming the decisions it builds, or `none`:

```markdown
## What Changes

Decisions: decision-14, decision-15.
```

A decision mentioned anywhere else in the proposal is background. A decision that no change builds (a principle, a working rule, or one built before the workspace used OpenSpec changes) says so with a `- no change: <why>` bullet in its Related list, so `factory index --review` stops listing it. `factory index` reads this line in every active and archived change of every store, and warns (failing under `--check`) when one side names the other and the other side does not, or when the line names a decision that does not exist. A proposal with no `Decisions:` line is not checked. Index also warns when a Related entry shaped like an ID (a task or decision ID, `change:<name>`, `spec:<id>` or a `knowledge/` path) names nothing in the workspace; free text, URLs, repo names and `groma:` references are not checked, and neither is a `change:` or `spec:` entry of a decision of a repo at `specs`, whose store the workspace does not read. Where an earlier version of `factory footprint` renumbered decisions, an archived change keeps the old numbers, and index takes what they are now from `.factory/renumbered`.

**Task to groma element.** A task names an element of a groma map in its `references`, as `groma:<element-id>` for the workspace's own map (`groma/` at its root) or `groma:<repo>/<element-id>` for the map in `targets/<repo>/groma/` (`backlog task edit <id> --add-ref groma:pilot/imu-driver`). `factory links` shows the element under the task and the task under the element (`factory links groma:pilot/imu-driver`), and checks each element with `groma view <element-id> --plain` in the map's folder: its status is `not found` when groma does not know it, `no map` when the folder has no map (as for a repo at `specs` or `full`, whose map lives in the repo, where `factory links` does not look; `factory view` does), and `not checked` when groma is not installed. To groma itself a `groma:` reference is only context. A map shows a task when it lists the `backlog` work source and the task names files: groma pins the task to the components that own its modified files (`backlog task edit <id> --modified-file <path>`, recorded as the work is done), or to a reference that is an exact source path. So a task with only `groma:` references is not on the map until work on it starts. `factory register` and `factory map` add the work source when they set up the workspace's own map or a repo's at `full`, where the board is in the map's repo; tasks of repos at `none` and `specs` are on no map, because groma cannot read a board in another repo.

**Spec to groma element.** A living spec names the code that builds it in its Purpose, on a line of its own: ``Code: `groma:<element-id>`, `groma:<element-id>`.`` An element is named as for a task, with `groma:<repo>/<element-id>` for a repo's map; a bare `groma:<element-id>` in a target repo's spec means that repo's map. A container or system covers its children's code. Name the elements a spec's requirements describe, not shared helpers every command uses. `factory index --review` reads these lines to find fast-lane tasks that touched a spec's code ([user-guide.md](user-guide.md) §5 lists the candidates); a spec with no `Code:` line is skipped. Only that line is read, not the rest of the Purpose. `factory index` warns, passing under `--check`, about an element on it that its map does not hold; one whose map is missing or cannot be checked (groma not installed) is not reported. When a change adds a capability, add its `Code:` line once the slice that builds it merges and `factory map` has added its elements.

**Archived change to the specs it changed.** OpenSpec shows no archived change, so `factory links` reads the folder names under `openspec/changes/archive/<date>-<name>/specs/` (see §5.2). A spec named there that no longer exists has the status `not found`.

**Doc to the items it cites.** A knowledge doc **cites** an item when a `sources:` entry's `resource` is the path of a task, decision, change, spec or knowledge doc in the workspace, relative to the doc or to the workspace root, with spaces as `%20`. A task or decision is found by the ID in its file name, and any file in a change's or spec's folder means that change or spec. URLs and other files are provenance only. `factory links` and `factory view` show the item under the doc as `cites` and the doc under the item as `cited by`, and `factory index --review` counts a doc cited this way as cited. The link is one-way: the item need not name the doc, and index does not ask it to. A doc's sources never change a note's research status, which follows only the decisions and tasks that rely on it (§4.1).

### 5.2 Exceptions to rule 4

These reads go to a tool's files because no command gives the data, or none gives it fast enough. Each is read-only. Every write goes through the tool's commands, but for the one write after the table.

| Reader | Reads | Why |
|---|---|---|
| `factory next` | Backlog.md task files under `backlog/tasks/` and `backlog/completed/`, and `backlog/config.yml`; the folder names under each store's `openspec/changes/`. In a workspace, also the board files of each registered repo, in `targets/<repo>/` or, at `full`, in its checkout, and the folder names under `openspec/changes/` in the checkout of each repo at `specs` and `full`; in a registered repo, the same files of that repo's board and store, and, to count the tasks ready in other repos and the global ones, the boards of its workspace and of the workspace's other repos | It runs at every session start and needs no Node start-up; reads the format the pinned Backlog.md writes |
| `factory work` | The task files and config `factory next` reads, on the board of the current workspace and of each of its repos, as `factory next` finds them; when none has the task, those of every other workspace listed on the machine. For the notices, what `factory notices` reads | It runs before each task, on several boards at once, so it needs no Node start-up |
| `factory notices` | The task files and config `factory next` reads, and the folder names under each store's `openspec/changes/` and its `archive/`; the boards are the workspace's and those in `targets/<repo>/` | It is made to run at every session start, so it needs no Node start-up |
| `factory footprint` | The task files and config `factory next` reads, and the same task files on other branches and worktrees, as `factory view` does. | It refuses to move a repo with a task in progress anywhere, and Backlog.md reads only the local checkout |
| `factory index`, `factory relink` | Each task's `documentation` in the task files `factory next` reads, and the folder names under each store's `openspec/changes/archive/` | `backlog task list --json` gives no documentation, and `backlog task view` gives one task per call |
| `factory view` | Task files on other branches and worktrees, of the workspace's board and of each repo's ([decision-12](../backlog/decisions/decision-12%20-%20The-factory-supports-parallel-work-in-worktrees-and-branches-but-does-not-prescribe-it.md)) | Backlog.md reads only the local checkout |
| `factory links`, `factory view`, `factory index` | The text of each decision file in `backlog/decisions/`, for its Related list, on the workspace's board and those in `targets/<repo>/`; `factory view` also in the checkout of each repo at `full` | Backlog.md gives one decision's text per call, and a call for each took most of these commands' time. Which decisions exist still comes from `backlog decision list`, and a file not in the expected shape is read with `backlog decision view`; retire the row when a command gives every decision's text |
| `factory links`, `factory view` | Folder names under an archived change's `specs/`; `factory view` also in the checkout of each repo at `specs` and `full` | `openspec show` does not find archived changes |
| `factory view` | The folder names under each active change's `specs/`, in the workspace's stores and in the checkout of each repo at `specs` and `full`, and the delta spec of a proposed spec when it is selected | `openspec list --specs` leaves out specs that are not living yet, and `openspec show` takes one change per call, which the first list would wait for |
| `factory index` | Each active and archived change's `proposal.md`, for its `Decisions:` line (§5.1) | No command shows a proposal's text, and `openspec show` does not find archived changes |
| `factory view` | An archived change's `proposal.md`, `design.md` and `specs/*/spec.md`, for its text, in the same stores | `openspec show` does not find archived changes. They are author-written markdown, frozen once archived; retire the row when OpenSpec shows archived changes |

Everything else `factory view` shows of a repo at `specs` or `full` comes from the same commands as for the workspace (`backlog task list --json`, `openspec list` and the like), run in that repo's checkout.

Add a row here before adding a reader; an upstream command that gives the data retires the row.

**The one write.** `factory register` and `factory map` set `automaticUpdates` to `false` in a groma map's `config.json`, and change nothing else in it. groma's background scanner updates otherwise move a map's scanners off the lockfile's versions after each scan, and only groma's interactive Plugins screen sets the key ([decision-15](../backlog/decisions/decision-15%20-%20The-factory-turns-off-gromas-automatic-scanner-updates-in-each-map-it-sets-up-the-one-write-to-a-tools-file.md)). A groma command for the setting retires it (TASK-112).

`factory footprint` moves a repo's `openspec/` and `groma/` folders whole and changes nothing in them. It takes the block `groma init` wrote out of the repo's `AGENTS.md` or `CLAUDE.md`, which no groma command does; to add it, it runs `groma init`, which leaves a map that exists as it is. To and from `full`, it moves the repo's `backlog/` whole too, so that no ID changes, then updates paths in the references and documentation of open tasks with `backlog task edit`, and adds or takes off the map's work source with `groma plugin add backlog` or `remove`.

## 6. Token-lean rules for agents

- Start from `knowledge/index.md`, `backlog task list --ready` and `openspec list`; never walk folders of bodies.
- Read frontmatter (`description`) first; open a body only if needed.
- Link instead of copying: a task links its OpenSpec change, it does not restate the requirement.
- Deterministic work goes in scripts (`tools/`), not prompts.
- Measure before and after a change meant to save tokens: `factory usage` ([usage-report.md](usage-report.md)).

## 7. Writing for agents

Agent-facing text follows mattpocock-skills' **writing-for-agents** skill at the version `factory.lock.yml` pins (`skills/mattpocock-skills/skills/productivity/writing-for-agents/` in the release folder), read in full before writing or reviewing such text ([decision-10](../backlog/decisions/decision-10%20-%20writing-for-agents-is-the-house-rule-for-agent-facing-text.md)). Agent-facing means an agent reads it as instructions:

- skills, prompts and subagent definitions;
- `CLAUDE.md` / `AGENTS.md` files and their templates (`templates/workspace/`);
- the skills' config docs (`templates/agents/`) and the task template (`templates/task.md`);
- text the factory CLI injects into a session (the session-start hook).

Human-only docs (README, the user guide, distribution, benchmarks) are not bound by it. Skills also follow its `SKILL-MECHANICS.md`: a flow a person starts is a user-invoked skill, and `/factory` is the router that names the others. Change agent-facing text in small edits, each checked with the reference-task bench ([benchmarks.md](benchmarks.md) §4) where a task covers it. The audit that led here is [writing for agents](../knowledge/research/writing-for-agents.md).

## 8. Open questions

1. **groma.md.** Trial agreed, and groma stays optional. TeensyPilot's scan (2026-12-16, [hands-on checks](../knowledge/research/tool-hands-on-checks.md)) gave components but no relationships, so a map is a file index more than an architecture for C and C++ today. Change `groma-maps` sets maps up and keeps them fresh; whether groma becomes a default waits for a second repo (see [org architecture](../knowledge/research/org-architecture.md) §6).
