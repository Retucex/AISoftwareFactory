---
id: DEC-0001
type: decision
title: Markdown and frontmatter conventions v1
status: review
stage: ideation
priority: p0
summary: Type folders, flat frontmatter, one shared status set, optional team/org layer; frontmatter is the source of truth and boards are views.
created: 2026-12-10
updated: 2026-12-10
---

# Markdown and frontmatter conventions (v1)

Every artefact the factory produces or consumes (ideas, requirements, research, decisions, questions, tasks) is a markdown file with YAML frontmatter. Humans read and edit them in Obsidian. Agents read them with plain file tools. Nothing here depends on a language, model, or hosting choice.

Assumptions are flagged with `> [!question] Guess` callouts (the repo rule in CLAUDE.md). Open questions are collected at the end.

This replaces the interim schema in CLAUDE.md rule 3, and follows the shared-schema sketch in the token-lean research report (`summary`, `depends_on`, status as a field). One naming difference: this doc uses `stage` rather than `phase`, to match the README's lifecycle stages.

## 1. Core rules

1. **Frontmatter is the source of truth.** Status, priority, stage and links live only in frontmatter. Boards, indexes and dashboards are views computed from it, never edited by hand.
2. **Frontmatter first, body second.** Every doc has a one-line `summary`. An agent triages by reading frontmatter only (the first ~15 lines) and opens the body only when it needs the detail. This is the main token saver.
3. **Flat and short.** No nested objects in frontmatter (Obsidian properties and most YAML tooling handle flat keys best). Lowercase enum values. ISO dates.
4. **Files never move.** A doc's folder is fixed by its type. Progress is a frontmatter change, not a file move, so links, git history and agent references stay stable.
5. **One subject per file.** Short docs. If a body passes about 150 lines, split it and link the parts.

## 2. Folder layout

A product that uses the factory gets one `work/` folder at its repo root. That folder is the Obsidian vault (or a folder inside a larger vault).

> [!question] Guess
> One `work/` per product repo. The alternative is one central vault for many products (open question 2).

```
work/
  01-ideas/          type: idea
  02-requirements/   type: requirement
  03-research/       type: research
  04-decisions/      type: decision
  05-tasks/          type: task
  questions/         type: question (any stage)
  boards/            .base files and other views (generated or declarative)
  factory.md         profile and settings for this folder (§8)
  templates/         one template per type
  archive/           optional; only for bulk cleanup, see §7
```

Folders are numbered in lifecycle order so they sort naturally, but they are grouped **by type, not by stage**. Why: a requirement is still a requirement when it is being tested; a decision or question can appear at any stage. The lifecycle stage is the `stage` field, which lets one doc move through stages without moving on disk.

Later stages (test, release, operate) are covered by tasks with `stage: test | release | operate`. New types such as `test-plan`, `release` or `incident` can get their own folder when they earn it.

> [!question] Guess
> Tasks are enough for test, release and operate work for now (open question 5).

## 3. IDs and filenames

- ID: `<PREFIX>-<4 digits>`, unique per prefix. Prefixes: `IDEA`, `REQ`, `RES`, `DEC`, `Q`, `TASK`.
- Filename: `<ID>-<slug>.md`, slug in kebab-case, at most 5 words. Example: `REQ-0012-user-can-log-in.md`.
- The filename never changes after creation, even if the title does. `title` in frontmatter is the human name.
- Next ID = highest existing ID for that prefix + 1.

> [!question] Guess
> Sequential IDs are fine for now, though two agents working in parallel can collide (open question 4).

## 4. Frontmatter schema

### 4.1 Common fields (every type)

| Key | Required | Values | Purpose |
|---|---|---|---|
| `id` | yes | `REQ-0012` | Stable reference, grep target |
| `type` | yes | `idea`, `requirement`, `research`, `decision`, `question`, `task` | Filtering |
| `title` | yes | short text | Human name |
| `status` | yes | see 4.2 | Board column |
| `stage` | yes | see 4.3 | Lifecycle filter |
| `priority` | yes | `p0`, `p1`, `p2`, `p3` | Sorts correctly as text; p0 is most urgent |
| `summary` | yes | one line, ≤ 120 chars | Lets agents skip the body |
| `owner` | no | `human` or an agent/person name | Who moves it next |
| `parent` | no | one wikilink | Tree: idea → requirement → task |
| `links` | no | list of wikilinks | Loose links |
| `depends_on` | no | list of wikilinks | Hard dependencies, usually questions or tasks |
| `tags` | no | list | Free-form, avoid inventing new ones casually |
| `team` | team/org only | short team slug | Who owns it, for multi-team filtering (§8) |
| `component` | team/org only | short slug | System, service or module it touches (§8) |
| `created` | yes | `YYYY-MM-DD` | |
| `updated` | yes | `YYYY-MM-DD` | Bump on any meaningful change |

Links are quoted wikilinks to the full filename without `.md`, for example `parent: "[[REQ-0012-user-can-log-in]]"`. Obsidian keeps them updated, and agents resolve them by the ID prefix (`REQ-0012-*`).

Omit optional keys that are empty rather than writing `key:` with nothing. Fewer lines, fewer tokens.

### 4.2 Status (shared by all types)

One status set for every type, so a single board can show everything.

| Status | Meaning | Decision reads as | Question reads as |
|---|---|---|---|
| `backlog` | Captured, not triaged | | asked |
| `ready` | Triaged, can be picked up | proposed | |
| `in-progress` | Someone is working on it | being drafted | being researched |
| `blocked` | Waiting on something in `depends_on`, or on a human | | waiting on a human |
| `review` | Done by its owner, needs a human or reviewer to accept | awaiting your call | answer proposed |
| `done` | Accepted / answered / shipped | accepted | answered |
| `dropped` | Will not be done; keep for history | rejected | moot |

A superseded decision stays `done` and gets `superseded_by`.

### 4.3 Stage

`ideation`, `requirements`, `research`, `design`, `build`, `test`, `release`, `operate`.

`stage` says where in the lifecycle the work belongs, not what type it is. A research note can be `stage: design`; a question can be `stage: build`.

### 4.4 Type-specific fields

Only add these when they apply.

| Type | Extra keys | Notes |
|---|---|---|
| idea | `source` | Who or what raised it |
| requirement | `kind: functional \| quality \| constraint`, `source` | Acceptance criteria go in the body as a checklist. `source` links an inherited standard (§8) |
| research | `confidence: low \| medium \| high`, `review_by: YYYY-MM-DD` | `review_by` flags findings that can go stale (versions, prices, APIs) |
| decision | `decided: YYYY-MM-DD`, `deciders`, `supersedes`, `superseded_by` | Lightweight ADR |
| question | `answer`, `ask: human \| agent` | `answer` is a one-line answer in frontmatter so blocked docs can be unblocked without reading the body |
| task | `assignee`, `pr`, `branch` | `parent` normally points at a requirement |

## 5. Body conventions

Fixed H2 headings per type, so an agent can pull one section by heading instead of reading the whole file. Keep sections short; delete a heading rather than leave it empty.

| Type | Sections |
|---|---|
| idea | Problem, Idea, Why now |
| requirement | Statement, Acceptance criteria, Out of scope |
| research | Question, Findings, Sources, Recommendation |
| decision | Context, Options, Decision, Consequences |
| question | Question, Context, Answer |
| task | Goal, Steps, Done when, Notes |

Guesses and assumptions in a body use a `> [!question] Guess` callout, so they can be grepped.

The templates in `templates/` implement this. They list optional keys empty for convenience; delete the ones you do not fill. `{{date:...}}` is filled by the Obsidian core Templates plugin.

## 6. Boards (Obsidian)

Because status lives in frontmatter, a board is just a query grouped by `status`.

1. **Core view, no plugins:** `boards/work.base` is an Obsidian Bases file (core plugin) with a table grouped by status, plus filtered views (open questions, my review queue, stale research). This always works.
2. **Kanban view:** a community plugin that adds a kanban layout to Bases, grouped by `status`, where dragging a card rewrites the `status` property. Several exist (for example [Kanban Bases View](https://community.obsidian.md/plugins/kanban-bases-view), [Bases Kanban](https://community.obsidian.md/plugins/bases-kanban), [Base Board](https://community.obsidian.md/plugins/base-board)).

   > [!question] Guess
   > I have not tested which one is most reliable (open question 3).
3. **Avoid as source of truth:** the classic [Obsidian Kanban](https://community.obsidian.md/plugins/obsidian-kanban) plugin stores cards in its own markdown file, which duplicates status and drifts from frontmatter. It is fine only as a generated, read-only snapshot.

Columns: `backlog`, `ready`, `in-progress`, `blocked`, `review`, `done` (hide `dropped`). Swimlanes or filters by `type`, `stage` or `priority`.

## 7. Token-lean rules for agents

- Find docs with grep or glob on frontmatter (`grep -l "^status: review" work/**/*.md`), not by reading folders of bodies.
- Read the first 15 lines first. Open the body only if `summary` is not enough.
- Link instead of copying. Never paste a requirement into a task; link it with `parent`.
- Write the answer to a question into its `answer` field as well as the body.
- Keep `done` docs where they are; filters hide them. Move to `archive/` only in bulk cleanups, because moving breaks links outside Obsidian.
- A generated `work/INDEX.md` (one line per doc: id, status, summary) plus a small validator script should come next, so an agent loads project state in one small read and bad frontmatter is caught by code, not prose. This is a follow-up, not part of v1.

## 8. Solo to many teams

The same conventions must work for one person on a side project and for a company with many teams, different architectures and APIs everyone must respect. The rule is: **the core never changes, larger setups only add optional fields and one extra layer of docs.** An agent written for the solo case still works in the corporate case.

### 8.1 Profile file

Each `work/` folder has one `work/factory.md` whose frontmatter configures it. Agents read it first (it is a few lines).

```yaml
---
type: config
profile: solo            # solo | team | org
namespace:               # e.g. PAY; empty for solo
required: []             # extra keys made mandatory, e.g. [team, component]
standards: []            # links to inherited standards, see 8.3
---
```

| Profile | What changes |
|---|---|
| `solo` | Nothing beyond this doc. `team`, `component` and `namespace` are omitted. |
| `team` | `team` optional, `component` usually required. Reviews may name `owner: human` reviewers. |
| `org` | `namespace` set, `team` and `component` required, inherited standards listed. |

### 8.2 IDs across teams

With a `namespace`, IDs become `<NS>-<PREFIX>-<4 digits>`, for example `PAY-REQ-0012`, so links between teams' folders never collide. Solo projects keep plain `REQ-0012`.

### 8.3 Inherited standards (architecture, APIs, policies)

Organisation-wide rules live outside any one product, in a shared `standards/` folder or repo that uses these same conventions. Typical contents: decisions (`DEC`) for architecture principles, requirements with `kind: constraint` for API contracts, security and compliance rules.

A product does not copy them. During requirements gathering, the requirements stage:

1. reads `standards` from `work/factory.md` and scans only the frontmatter (`summary`, `component`, `tags`) of those docs;
2. for each standard that applies, creates a local requirement with `kind: constraint` and `source: "[[<standard file>]]"`, so it shows on the board and can be traced;
3. raises a `question` when a standard is unclear or conflicts with a product need.

This keeps context small (only the standards that apply are linked, and only their summaries are read) and lets solo projects skip the whole layer.

> [!question] Guess
> Standards are pulled in by linking, not by copying or by a package manager. How the shared `standards/` folder reaches each repo (git submodule, a second Obsidian vault, a checkout step) is left to the org and kept out of the core conventions.

## 9. Open questions

1. **Type folders vs stage folders.** You asked for a layout per lifecycle stage. I recommend type folders with `stage` in frontmatter (§2) because files never have to move. Fine with that?
2. **Where `work/` lives.** Inside each product repo (my guess), or in one central Obsidian vault that points at many products?
3. **Kanban plugin.** Do you already use one? Otherwise I can test the Bases kanban plugins and pick one.
4. **ID collisions.** Sequential IDs read well but parallel agents can collide. Alternatives: date-based IDs (`TASK-20261210-1`), or a small script that reserves the next ID. Keep sequential for now?
5. **More types.** Should test plans, releases and incidents get their own types now, or wait until the later stages are built?
6. **Profiles.** Do `solo`, `team`, `org` match how you picture it, or is two levels (personal, corporate) enough?
