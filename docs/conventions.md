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

### 2.1 Three different things

| Thing | What it is | Example |
|---|---|---|
| **Toolkit** | This repo: skills, prompts, agents, templates, scripts. Installed into workspaces, never holds project work. | `AISoftwareFactory` |
| **Workspace (hub)** | Where ideas, research, questions and cross-repo planning live, before and across code repos. | `acme-factory`, or a product repo itself |
| **Product repo** | Code plus the specs and tasks that change that code. | `billing-api`, `mobile-app` |

An idea can exist before any code repo, can target one or several existing repos, can pull context from repos it will not change, or can turn into a brand-new product. So ideas cannot live only inside product repos.

### 2.2 Options considered

| Option | Good | Bad |
|---|---|---|
| A. Everything inside each product repo | Specs and tasks sit next to code; simplest for one product | No home for an idea that has no repo yet, or one that spans repos |
| B. Everything in one central workspace repo | One place to see everything; new products are easy | Specs drift away from the code they describe; OpenSpec and Backlog.md expect to sit in the code repo |
| **C. Hub plus product repos (recommended)** | Ideas and cross-repo work in the hub; specs and tasks next to code | Two places to look, solved by the hub's index and Backlog.md workspaces |

### 2.3 The recommended layout

```
workspace (hub)                      product repo (one per codebase)
  knowledge/                           openspec/     specs and changes for this code
    index.md, log.md                   backlog/      tasks and decisions for this code
    ideas/        type: idea           knowledge/    optional: research and questions about this code only
    research/     type: research
    questions/    type: question
    repos/        type: repo, one per product repo (OKF `resource` = repo URL)
  architecture/   systems, interfaces, domains (see org-architecture.md)
  backlog/        cross-repo and portfolio tasks only
  openspec/       optional: shared requirements (an OpenSpec store) for the team or org
```

Rules:

- **Specs and tasks live where the code is.** A product repo's `openspec/` and `backlog/` describe that repo only. The hub's `backlog/` holds work that has no single repo yet: research, bootstrapping a new product, changes that touch several repos.
- **Ideas say which repos they touch.** `repos: [billing-api, mobile-app]` names `repos/` docs in the hub. A `repos/` doc gives the repo URL in `resource`, plus a one-line `description` and owner, so agents can pull context from a repo without cloning it blindly.
- **Promoting an idea** opens an OpenSpec change in each target repo (with a linked task in that repo's backlog). For a new product, the factory first creates the repo, runs the OpenSpec and Backlog.md setup in it, and adds a `repos/` doc.
- **Solo case:** the hub and the product repo are the same repo. All folders sit side by side, nothing else to configure. A second product later just means a second repo and a `repos/` doc.
- **Org case:** usually one hub per team, and an org-level OpenSpec store for shared requirements (APIs, architecture, compliance).

Folders are by type; lifecycle stage is a field, so files never move.

> [!question] Guess
> The names `knowledge/` and `repos/`, one hub per team, and Backlog.md workspaces giving a combined board across hub and product repos are my assumptions. The workspace feature still needs a hands-on check. Later types (`runbook`, `incident`, `test-plan`) get their own folder when the later stages are built.

## 3. Who owns what

| Stage | Artefact | Owner | Where |
|---|---|---|---|
| Ideation | Idea | factory (OKF) | `knowledge/ideas/` |
| Requirements | Requirements and scenarios | OpenSpec | `openspec/specs/`, deltas in `openspec/changes/<name>/` |
| Requirements | Constraints (teams, APIs, compliance) | OpenSpec, raised via factory questions | see §6 |
| Research | Research note | factory (OKF) | `knowledge/research/` |
| Any | Open question for a human or agent | factory (OKF) | `knowledge/questions/` |
| Design | Design for one change | OpenSpec | `openspec/changes/<name>/design.md` |
| Design | Architecture map of one repo | groma.md (trial) | `groma/` in the product repo |
| Design | Org and team landscape: systems, interfaces, owners | factory (OKF) | `architecture/` in hubs, see [org-architecture.md](org-architecture.md) |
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

No profiles. Larger setups switch features on by using them, and the tools already carry most of the weight:

- **Many repos or teams:** Backlog.md workspaces span several repos; OpenSpec stores hold platform-owned shared requirements.
- **Architecture, APIs, compliance:** during requirements gathering the factory asks about them (as `question` docs when unclear) and records them as OpenSpec requirements, shared ones in a store.
- **Ownership:** add `team` or `component` to factory docs only when a project has them. Solo projects never see these keys.

> [!question] Guess
> This replaces the solo/team/org profiles from v1, since you disliked needing profiles at all. OpenSpec stores are beta, so the shared-requirements part may need a fallback.

## 7. Token-lean rules for agents

- Start from `knowledge/index.md`, Backlog.md's task list and OpenSpec's change list; never walk folders of bodies.
- Read frontmatter (`description`) first; open a body only if needed.
- Link instead of copying: a task links its OpenSpec change, it does not restate the requirement.
- Put a question's answer in its `answer` field as well as the body.
- Regenerate `index.md` with a script, not by hand; deterministic work goes in scripts.

## 8. Open questions

1. **Hub plus product repos (§2).** Does that match how you picture it, and is one hub per team the right default for orgs?
2. **Index script.** Write a small script that rebuilds `knowledge/index.md` (and validates frontmatter) now, or wait until there are enough docs?
3. **groma.md.** Trial agreed (2026-12-10). The org-wide design built on it is in [org-architecture.md](org-architecture.md).
