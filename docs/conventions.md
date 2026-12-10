---
type: convention
title: Markdown and frontmatter conventions
description: Which tool owns which artefact (OpenSpec, Backlog.md, OKF), the OKF frontmatter for the factory's own types, and how agents stay token-lean.
status: draft
tags: [conventions, okf, openspec, backlog-md]
---

# Markdown and frontmatter conventions (v2)

The factory composes existing tools instead of inventing its own formats (decided 2026-12-10, see the research note *existing-tools-vs-factory*):

- **[OpenSpec](https://github.com/Fission-AI/OpenSpec)** owns *what and why*: specs, change proposals, delta requirements, design notes.
- **[Backlog.md](https://github.com/MrLesk/Backlog.md)** owns *status and flow*: tasks, decisions, milestones and the board.
- **OKF (Open Knowledge Format)** is the file format for everything the factory adds on top: ideas, research, questions, and later runbooks and incidents.

This doc only covers what those tools leave open: where things go, the factory's own types, and the glue. Assumptions are flagged with `> [!question] Guess` callouts.

## 1. Core rules

1. **One owner per artefact.** Each kind of document has exactly one home (§3). Never keep a second copy of a status, a requirement or a decision somewhere else; link to it.
2. **Frontmatter first, body second.** Every factory doc has a one-line `description`. Agents triage from frontmatter, folder `index.md` files and tool CLIs, and open a body only when they need it.
3. **Use the tools' CLIs, not their files.** Agents query and change Backlog.md and OpenSpec through their commands (with plain or JSON output) rather than reading or hand-editing their files.
4. **Flat, short frontmatter.** No nested maps in factory types (Obsidian Properties shows them poorly). Lowercase values, ISO dates.
5. **One subject per file.** If a body passes about 150 lines, split it and link the parts.

## 2. Where things live

### 2.1 The adoption rule

People adopt the factory one at a time: one engineer on personal work, then the same engineer at work while teammates carry on as before, then their whole team, then more teams over months. Every step must be painless, for greenfield and brownfield code alike, and **nobody who has not adopted the factory may be pushed into a silo**. Three rules follow:

1. **Zero footprint by default.** The factory never needs to add files to a repo it does not own. Its own artefacts can live entirely in a workspace outside that repo.
2. **Output goes through the team's normal channels.** Code, branches, pull requests, PR descriptions, and the team's existing tracker and docs. Non-adopters see good PRs and clear write-ups, never a requirement to install or learn anything.
3. **Moving up a level is a move, not a migration.** The same files work at every level; adopting more means moving folders closer to the code or into a shared workspace, without rewriting them.

### 2.2 Three different things

| Thing | What it is | Example |
|---|---|---|
| **Toolkit** | This repo: skills, prompts, agents, templates, scripts. Installed into workspaces; never holds project work. | `AISoftwareFactory` |
| **Workspace** | Where ideas, research, questions, and any specs, tasks or maps kept outside a repo live. Personal, team or org. | `my-factory` (private), `payments-factory`, or a product repo itself |
| **Product repo** | Code. Hosts factory files only if its team has chosen to. | `billing-api` |

### 2.3 Workspace layout

```
workspace/
  knowledge/
    index.md, log.md
    ideas/  research/  questions/
    repos/            type: repo, one per repo the workspace works on
  architecture/       landscape: systems, interfaces (team and org workspaces, see org-architecture.md)
  backlog/            Backlog.md, for work tracked here (labelled by repo)
  targets/<repo>/     specs and map for a repo with footprint none:
    openspec/           OpenSpec for that repo
    groma/              architecture map of that repo
```

Each `repos/` doc says where that repo's factory files live, with one key:

| `footprint` | Specs (`openspec/`) | Tasks (`backlog/`) | Map (`groma/`) | Typical moment |
|---|---|---|---|---|
| `none` | workspace `targets/<repo>/` | workspace `backlog/` | workspace `targets/<repo>/` | Lone adopter in a shared repo |
| `specs` | in the repo | workspace or repo | in the repo | Team has agreed to keep specs and the map next to the code |
| `full` | in the repo | in the repo | in the repo | Team uses the factory day to day; also every solo or greenfield repo |

Agents always resolve paths through the `repos/` doc, so moving a repo from `none` to `full` is: move its `targets/<repo>/` folders into the repo, move its tasks, change one key.

### 2.4 The adoption path

| Level | Setup | What others see |
|---|---|---|
| **Solo, personal** | One repo that is both workspace and product (`footprint: full`). | Nobody else involved. |
| **One adopter at work** | A private personal workspace; shared repos registered with `footprint: none`. | Normal branches and PRs, with good descriptions drawn from the spec. Nothing else changes. |
| **Whole team** | A team workspace (or the personal one, promoted and shared); team repos move to `specs` or `full`. Personal workspaces keep personal notes and link to the team one. | The team's repos gain `openspec/` and maybe `backlog/`; other teams still see only PRs. |
| **Many teams** | Each team keeps its own workspace; an org workspace adds the landscape and shared requirements (OpenSpec store). Teams that have not adopted are still registered as repos with `footprint: none`, so their systems appear in the landscape from scans alone. | Non-adopting teams collaborate exactly as before. |

### 2.5 Greenfield and brownfield

- **Greenfield:** an idea is promoted, the factory creates the repo with `footprint: full`, and registers it in the workspace.
- **Brownfield:** the factory registers the existing repo (`footprint: none` unless the team agrees otherwise), scans it with groma, and links existing docs, issues and ADRs by URL in OKF `resource` fields instead of importing them. Specs are written only for the parts being changed (OpenSpec's delta model fits this), so coverage grows with the work, never as a big up-front project.

### 2.6 Bridges to the team's existing tools

Where a team uses another tracker or wiki, adapters in `adapters/<tool>/` mirror the relevant items (for example a Backlog.md task to an existing issue, linked both ways by URL), so adopters and non-adopters work on the same items.

> [!question] Guess
> Not yet verified: that OpenSpec and groma run happily on a folder outside the repo they describe (`targets/<repo>/`), and that a Backlog.md board can filter by a repo label. Both need a hands-on check. Tracker bridges are later work. Folder names (`knowledge/`, `targets/`) are my picks.

## 3. Who owns what

| Stage | Artefact | Owner | Where |
|---|---|---|---|
| Ideation | Idea | factory (OKF) | `knowledge/ideas/` |
| Requirements | Requirements and scenarios | OpenSpec | `openspec/` in the repo or in `targets/<repo>/` (§2.3) |
| Requirements | Constraints (teams, APIs, compliance) | OpenSpec, raised via factory questions | see §6 |
| Research | Research note | factory (OKF) | `knowledge/research/` |
| Any | Open question for a human or agent | factory (OKF) | `knowledge/questions/` |
| Design | Design for one change | OpenSpec | `openspec/changes/<name>/design.md` |
| Design | Architecture map of one repo | groma.md (trial) | `groma/` in the repo, or `targets/<repo>/groma/` (§2.3) |
| Design | Org and team landscape: systems, interfaces, owners | factory (OKF) | `architecture/` in team and org workspaces, see [org-architecture.md](org-architecture.md) |
| Design | Decision (ADR) | Backlog.md | `backlog/decisions/` |
| Build, test, release, operate | Work items and their status | Backlog.md | `backlog/` |
| Small fix (fast lane) | One Backlog.md task, no OpenSpec change | Backlog.md | `backlog/` |

Typical flow: an idea is accepted, becomes an OpenSpec change (`proposal.md`), and gets one Backlog.md task per change (or per group in its `tasks.md`), linked by the change name. Archiving the change merges its deltas into the living specs.

## 4. Factory types (OKF)

OKF requires only `type`; everything else is optional and unknown keys are kept. Factory docs use these keys and nothing more.

| Key | Types | Values | Purpose |
|---|---|---|---|
| `type` | all | `idea`, `research`, `question`, `repo` | OKF required field |
| `title` | all | short text | Human name |
| `description` | all | one line, ≤ 120 chars | What agents read instead of the body |
| `status` | all | see below | Filtering |
| `stage` | all | `ideation`, `requirements`, `research`, `design`, `build`, `test`, `release`, `operate` | Lifecycle filter |
| `priority` | idea, question | `high`, `medium`, `low` | Same words Backlog.md uses |
| `tags` | all | list | OKF core field |
| `repos` | idea, research, question | list of `repos/` doc names | Which product repos it targets or reads from |
| `footprint` | repo | `none`, `specs`, `full` | Where that repo's factory files live (§2.3) |
| `change` | any | OpenSpec change name | Link to the spec side |
| `tasks` | any | list of Backlog.md task IDs | Link to the work side, and what a question blocks |
| `stale_after` | research | `YYYY-MM-DD` | OKF field: when findings need re-checking |
| `sources` | research | OKF source list | Provenance, per OKF (the one allowed nested key) |
| `answer` | question | one line | Lets blocked work resume without reading the body |
| `team`, `component` | any, optional | short slugs | Only when a project has teams or components (§6) |

Statuses, per type:

- **idea:** `new`, `exploring`, `promoted` (became an OpenSpec change), `dropped`
- **research:** OKF's own `draft`, `stable`, `deprecated`
- **question:** `open`, `answered`, `moot`

Identity and links follow OKF: a doc's ID is its path without `.md` (`ideas/offline-mode`), filenames are kebab-case, and body links are relative markdown links (`[offline mode](../ideas/offline-mode.md)`), which Obsidian also follows. No numeric IDs, so parallel agents cannot collide.

Bodies use fixed H2 headings so an agent can pull one section:

| Type | Sections |
|---|---|
| idea | Problem, Idea, Why now |
| research | Question, Findings, Recommendation (sources go in frontmatter) |
| question | Question, Context, Answer |
| repo | What it is, Owner and contacts, How to get context (where its architecture map or docs are) |

Templates are in `templates/`.

## 5. Boards

The board is **Backlog.md's own board** (terminal and web UI), computed from its task files. Nothing to sync.

For Obsidian, `boards/work.base` is a Bases view (core plugin) over `backlog/` tasks plus open factory questions, grouped by status. It reads frontmatter directly, so it never drifts.

> [!question] Guess
> The Bases file assumes Backlog.md task frontmatter uses `status` and `priority` keys. Not yet checked against a real Backlog.md project.

## 6. Solo to many teams

No profiles and no modes: the adoption path in §2.4 is the whole story. Larger setups switch features on by using them:

- **Many repos or teams:** one workspace per person or team, an org workspace above them; Backlog.md workspaces span repos; OpenSpec stores hold shared requirements.
- **Architecture, APIs, compliance:** gathered during requirements (as `question` docs when unclear) and recorded as OpenSpec requirements, shared ones in a store. The landscape is in [org-architecture.md](org-architecture.md).
- **Ownership:** add `team` or `component` to factory docs only when a project has them.

## 7. Token-lean rules for agents

- Start from `knowledge/index.md`, Backlog.md's task list and OpenSpec's change list; never walk folders of bodies.
- Read frontmatter (`description`) first; open a body only if needed.
- Link instead of copying: a task links its OpenSpec change, it does not restate the requirement.
- Put a question's answer in its `answer` field as well as the body.
- Regenerate `index.md` with a script, not by hand; deterministic work goes in scripts.

## 8. Open questions

1. **Adoption path (§2).** Decided 2026-12-10: gradual, zero-footprint adoption with no silos. Open: is the `footprint` key with three values the right knob?
2. **Index script.** Write a small script that rebuilds `knowledge/index.md` (and validates frontmatter) now, or wait until there are enough docs?
3. **groma.md.** Trial agreed (2026-12-10). The org-wide design built on it is in [org-architecture.md](org-architecture.md).
