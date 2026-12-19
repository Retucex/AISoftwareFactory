---
type: research
title: Organisation-wide architecture with groma.md
description: How per-repo groma.md maps roll up into a team and org architecture landscape that agents can query cheaply.
status: draft
stage: design
tags: [architecture, groma, c4, multi-team]
repos: []
stale_after: 2027-03-10
---

# Organisation-wide architecture with groma.md

> [!summary] TL;DR
> groma.md maps **one repo** (system → containers → components). It does not document any cross-repo or org-level view. So: let groma own the detail inside each repo, and have the factory keep a thin **landscape** layer in the workspaces (systems, the interfaces between them, owners), rebuilt by a script from each repo's groma bundle. Agents read the landscape first and drill into a repo's groma map only when a change touches it.

## 1. What groma gives us (per repo)

- A deterministic scan (no AI calls) of source code into a C4 map, stored as an OKF 0.2 bundle in `groma/`, one markdown doc per element with its relationships.
- Curated fields (names, descriptions, added relationships) survive rescans.
- Drafts: planned elements shown beside real ones until code matches.
- Backlog.md tasks pinned to the components they touch.
- A GitHub Action that comments architecture diffs on PRs (public repos).
- `groma view <file>`: which element owns a file. Cheap lookups for agents.

Source: [groma.md README](https://github.com/MrLesk/Groma.md).

> [!question] Guess
> Its README says nothing about the C4 system-landscape level, external systems or cross-repo links, so I assume there are none. Its exact frontmatter keys are also unchecked. Both need a hands-on trial (§6).

## 2. Three layers, each owning only its level

| Layer | Owns | Where | Kept current by |
|---|---|---|---|
| **Repo** | Containers, components, code references | `groma/` in each product repo | groma scans, PR action |
| **Team workspace** | The team's systems, the interfaces between them, external dependencies | `architecture/` in the team workspace | aggregator script (§4) plus human curation |
| **Org workspace** | Domains, which team owns which system, cross-team interfaces, org standards | `architecture/` in the org workspace, plus the org OpenSpec store | aggregator reading team workspaces |

Each layer stores **summaries and links only** for the layer below, never copies. A solo developer has just the repo layer (and maybe one workspace that is the same repo); nothing above it exists until it is needed.

## 3. Landscape docs (OKF, in a workspace's `architecture/`)

| Type | One per | Key fields | Body |
|---|---|---|---|
| `system` | deployable system (usually one repo) | `title`, `description`, `team`, `domain`, `resource` (repo or its `groma/` bundle), `status` (`planned`, `live`, `retired`) | Purpose, relationships (`uses` / `used by`, as relative links) |
| `interface` | API, event stream or shared schema between systems | `owner` (system), `consumers` (systems), `kind` (`http`, `event`, `schema`, ...), `resource` (contract file in the owning repo, e.g. an OpenAPI file), `version`, `status` | What it guarantees, change policy |
| `domain` | business area (org workspace only) | `title`, `description`, `teams` | Systems in it |

`interface` docs are how "APIs to respect" becomes concrete: the contract file stays in the owning repo, the landscape says who owns and who consumes it, and org rules about interfaces live as requirements in the OpenSpec store.

## 4. The aggregator (a factory script, not an agent)

> [!note] Built as a skill
> `/factory-landscape` (change `landscape-skill`, TASK-82) does steps 1 to 3 as a skill over `groma view`: name matching and gaps need judgement. `knowledge/index.md` serves as the index in step 4, unmatched relationships are guesses in the `system` doc, and reading team workspaces from an org workspace is not built.

For each repo registered in the workspace's `knowledge/repos/`:

1. Find its `groma/` bundle through the repo doc's `footprint` (in the repo, or in the workspace's `targets/<repo>/`), and read only the top-level element (system name, description, outgoing relationships).
2. Create or refresh the matching `system` doc. Like groma itself, it refreshes generated fields and keeps curated ones.
3. Resolve relationships that point outside the repo by matching them to other registered systems or `interface` docs. Unmatched ones are listed in a `question` doc for a human.
4. Rebuild `architecture/index.md`.

An org workspace runs the same script over its team workspaces' `architecture/` folders instead of over repos. Deterministic, zero tokens, and agents never hand-maintain the landscape.

## 5. How the lifecycle uses it

- **Ideation and requirements:** an idea's `repos:` plus the landscape relationships give its blast radius: which systems, interfaces and owning teams are affected. The factory raises `question` docs to those teams, and pulls the relevant org standards from the OpenSpec store.
- **New product:** the idea adds a `system` doc with `status: planned` to the landscape, plus groma drafts once the repo exists. Planned architecture is visible before code, at every level.
- **Design:** an OpenSpec `design.md` links to the groma elements and `interface` docs it changes; a changed interface automatically lists its consumers to notify.
- **Build and review:** groma's PR action shows the architecture diff; the aggregator flags any new cross-system relationship that has no `interface` doc.
- **Governance (later):** a checker compares the landscape against org standards, for example "no direct database access across systems", and opens Backlog.md tasks for violations.
- **Token cost:** agents read `architecture/index.md` (one line per system), then one `system` doc, then `groma view` for files. They never load a whole org's maps.

## 6. Trial plan

1. Run groma on two related repos; record its bundle layout, frontmatter keys and how it represents external dependencies. *Partly done:* layout, keys, external systems and the outside-repo workaround are in [hands-on checks](tool-hands-on-checks.md). TeensyPilot was scanned on 2026-12-16 with the pinned scanners: 31 elements (one component per source file) but no relationships, its C# projects unanalysed (pre-SDK `.csproj`), and two X-macro files had to be excluded before the cpp scanner produced anything. A second, related repo is still to do; change `groma-maps` builds the setup and refresh.
2. Hand-write `system` and `interface` docs for those two; check they read well in Obsidian.
3. Write the aggregator against what step 1 found.
4. Decide whether `domain` is needed, or whether `team` plus tags is enough.

## 7. Open questions

1. Is one org workspace above team workspaces right, or should the org layer be the OpenSpec store alone?
2. ~~Should interface contracts follow a standard format?~~ Decided 2026-12-10: format-agnostic; `resource` links whatever contract exists.
