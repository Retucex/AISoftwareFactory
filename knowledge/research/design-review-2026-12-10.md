---
type: research
title: Design review decisions and tool facts (2026-12-10)
description: The 33 owner-approved decisions from the grilling review, and the OpenSpec and Backlog.md facts behind them. Not yet applied to the docs.
status: draft
stage: design
tags: [decisions, openspec, backlog-md, grilling]
repos: []
stale_after: 2027-03-10
sources:
  - title: Fission-AI/OpenSpec README, docs/stores-beta/user-guide.md, docs/cli.md, docs/agent-contract.md (marked legacy; openspec.dev/docs not checked)
    resource: https://github.com/Fission-AI/OpenSpec
  - title: MrLesk/Backlog.md README, CLI-INSTRUCTIONS.md, ADVANCED-CONFIG.md
    resource: https://github.com/MrLesk/Backlog.md
---

## Question

What did the owner decide in the three grilling rounds (33 questions, every recommendation accepted), and which tool facts were those decisions based on? Recorded here because they are **not yet applied** to [README](../../README.md), [conventions](../../docs/conventions.md) or [org architecture](org-architecture.md). Once they are applied on a branch, and the ADRs are recorded with `backlog decision`, this doc can be retired.

> [!note]
> The [Pocock skills research](matt-pocock-skills.md) may change some of these, notably the decision on question docs in round 3.

## Findings

### Round 1

- **Toolkit dogfooding:** this repo is also its own workspace, a solo repo with `footprint: full` that has `knowledge/`, `backlog/` and `openspec/`. The rule becomes "never holds *other* projects' work". `docs/org-architecture.md` moves to `knowledge/research/`.
- **Stages:** ideation, requirements, research, design, build, test, release, operate. They are labels, not gates, and Design stays as a stage.
- **Adapters and bridges:** an adapter (`adapters/<tool>/`) makes the toolkit run on an AI tool or stack. A bridge (`bridges/<tool>/`) mirrors items to a team's own tracker or wiki.
- **System of record:** at `none` (and at `specs` if the team keeps its tracker), the team's tracker owns status. The Backlog.md task is a working copy with a link and private sub-steps. *Needs an ADR.*
- **Private working copies:**
  - specs at `none` are private and partial; the team picks a seed when it moves up a level;
  - decisions about shared code must be published through the team's channel (PR or their ADR folder);
  - question docs are private tracking, and the actual ask goes through the other team's channel, linked in `resource`.
- **Links:** relative markdown links only, no wiki-links.
- **`footprint: specs`:** tasks live in the workspace (or the team tracker), never "or repo".
- **Frontmatter:**
  - §4 becomes a full key registry, adding `resource`, the landscape keys and `ai_disclosure`;
  - the `repo` type's statuses are `active` and `archived`;
  - systems and interfaces use `planned`, `live` and `retired`, not `draft`.
- **Greenfield:** promotion creates the repo (`full`) and opens the first change inside it.
- **Fast lane:** the test is "does it change a requirement?", not size.

### Round 2 (based on the tool facts below)

- **Specs at `none`:** each `targets/<repo>/` is an OpenSpec **store**, used with `--store <repo>`, and the `repos/` doc records the store id.
- **"Workspace":** keep the word. Always write "Backlog.md workspace" for that tool's own feature.
- **Statuses:** use Backlog.md's defaults (`To Do`, `In Progress`, `Done`), with no "review" status.
- **Set up this repo:**
  - install the CLIs and run `backlog init` and `openspec init` here (ask before any global npm install);
  - ADRs go through `backlog decision`, never `docs/adr/`.
- **Product glossary:** a product's `GLOSSARY.md` sits next to its `openspec/` and follows the repo's footprint.
- **Bridges v1:** link only. The task holds the tracker URL in `references`, and agents read live status through that tracker's CLI or API.
- **Stores:** every team or org workspace's own `openspec/` is a store, and repos reference it as read-only context.
- **Interface contracts:** format-agnostic; `resource` links whatever contract exists.
- **Index script:** write it now. It rebuilds `knowledge/index.md`, validates frontmatter, and lives in `tools/`.
- **Toolkit install:** adapters install the toolkit for each AI tool. A workspace holds only a `factory.yml` with the toolkit version.

### Round 3

- **Questions:** a question about a task uses `backlog task ask` / `answer` / `promote-answer`. An OKF `question` doc is only for questions with no task. *The Pocock findings may change this; see below.*
- **Ideas:** stay OKF docs, and Backlog.md drafts are never used.
- **Registration:** each repo is registered in exactly one workspace, the widest that works on it.
- **Employer code:** a workspace about employer code stays on the employer's infrastructure or local only. Requirements gathering always asks about this.
- **AI disclosure:** optional `ai_disclosure` key in the repo doc. The default is a one-line note in the PR. If a team forbids AI contributions, the factory refuses to work on that repo.
- **Toolkit layout:** flat folders by kind (`skills/`, `agents/`, `prompts/`, `templates/`, `tools/`, `adapters/`, `bridges/`), with `stage` in frontmatter.
- **`factory.yml`:** holds the workspace kind (personal, team or org), the toolkit version, its own store id, and the stores it references.
- **First slice:** the "one adopter at work" flow, end to end on a real repo, plus the index script.
- **License:** Apache-2.0.

A summary of the planned doc edits, branch first and never `main`, was shown to the owner but not yet confirmed. Reconstruct it from the decisions above.

## Facts gathered (not saved in any file)

- **OpenSpec:**
  - the CLI uses the nearest `openspec/` above the working directory; there is no path flag;
  - specs outside the code repo only work through **stores** (beta): a git repo with `openspec/` and `.openspec-store/store.yaml`, registered per machine with `openspec store register`, selected with `--store <id>`;
  - a code repo can opt into a store with `store:` or `references:` in `openspec/config.yaml`;
  - `openspec list --json` and `show`/`status`/`validate --json` exist.
  - Sources: the Fission-AI/OpenSpec README and `docs/stores-beta/user-guide.md`, `docs/cli.md`, `docs/agent-contract.md`. Those docs are marked legacy in favour of openspec.dev/docs, which was not checked.
- **Backlog.md:**
  - `backlog_directory` must be project-relative; paths outside the project are ignored, though a symlink pointing outside is accepted;
  - a "Backlog.md workspace" lists child projects in `projects:`;
  - default statuses are `To Do`, `In Progress`, `Done`, and priorities are stored lowercase;
  - `task list --labels` and `--json` (schemaVersion 1) exist;
  - decisions live in `backlog/decisions/` with statuses proposed, accepted, rejected and superseded;
  - task questions are stored in the task body;
  - the frontmatter key names **are not documented**; the JSON fields include `assignees` (plural), `labels` and `dependencies`;
  - drafts are not defined.
  - Sources: the MrLesk/Backlog.md README, `CLI-INSTRUCTIONS.md`, `ADVANCED-CONFIG.md`.
- **Not installed:** `backlog`, `openspec` and `groma`.

### Round 4 (Pocock findings, in progress)

- **Spec content:** OpenSpec stays the system of record for specs; `proposal.md` borrows to-spec's sections (problem, solution, user stories, implementation decisions, testing decisions with testing seams, out of scope).
- **Slicing:** a change is split into vertical slices, one Backlog.md task each, linked with native dependencies and labelled with the change id. The fast lane stays one task.
- **Wayfinding:** efforts too big for one change get a map with decision tasks (research, prototype, grilling or task; agent or human), worked from the frontier on Backlog.md. A map is a Backlog.md parent task labelled `map` in the workspace that holds the effort; its decision tasks are child tasks with dependencies.
- **Question docs (narrows round 3):** an open question inside an effort is a decision task; a question about one task uses `backlog task ask`; an OKF `question` doc only tracks an ask sent to people outside the workspace.
- **Asks to other teams:** use to-questionnaire's format, sent through that team's channel; the question doc's `resource` links to it.
- **PR descriptions:** the pr skill for every PR, with the `ai_disclosure` line; at `none` it never links or quotes the private spec.
- **Vocabulary:** issue tracker and issue mean the team's own tool; task means a Backlog.md item; avoid "ticket".
- **Positioning and distribution:** the factory is a distribution. Its own skills cover only the gaps (workspaces, footprint, living specs, landscapes, registration, stores, bridges), and it installs and pins everything it depends on: one install per adapter driven by a shipped lockfile (Pocock plugin, Backlog.md, OpenSpec, groma); `factory.yml` records the toolkit version; a `doctor` check reports and offers fixes, asking before any global install. README: "a distribution that assembles proven tools and fills the gaps between them".
- **Triage:** all five triage states are Backlog.md labels where Backlog.md is the system of record (`full`, personal workspaces, the toolkit). `needs-info` pairs with `backlog task ask`; `wontfix` is set just before archiving. Where a team issue tracker owns status, its triage is read through the bridge and only `ready-for-agent`/`ready-for-human` go on the working copy.
- **domain-modeling locations:** configured through its `domain.md`; ADRs via `backlog decision` into `backlog/decisions/`; glossary next to the product's `openspec/`, following footprint (workspace at `none`).
- **Pocock plugin:** pinned by commit sha in the lockfile and used unmodified; differences go through its config files. Fork only if a needed upstream change is refused, then record why with `backlog decision`.
- **Pocock config at `none`/`specs`:** the factory's register-repo skill replaces `setup-matt-pocock-skills`, writing the three config docs to the workspace `targets/<repo>/agents/` from the `repos/` doc. The upstream setup runs only at `full`.
- **Pointer into the session:** the pointer to those docs reaches the agent's context with no file in the product repo; each adapter says how. Claude Code adapter: start in the workspace with the product repo added as a working directory (needs a live test).
- **Backlog.md tracker doc:** the toolkit ships one "Other" tracker doc mapping skill operations to the `backlog` CLI, with a Wayfinding operations section; finalised after the hands-on Backlog.md check.
- **Install location:** pinned tools go into a factory-managed prefix per user, versioned by toolkit release; global installs are opt-in and asked for by `doctor`.
- **Upgrades:** bump `factory.yml`, `doctor` installs the matching pins, release notes list migrations; never silent.
- **Footprint knob:** one `footprint` key with exactly `none`, `specs`, `full`, set in the `repos/` doc (closes conventions §2 open question).
- **Installer stack:** a small POSIX shell script reading a YAML lockfile; Node required only for the Backlog.md and OpenSpec npm packages; adapters add tool-specific steps.
- **groma:** optional in the lockfile until its trial passes; `doctor` reports it missing without failing.
- **Questions on a task (replaces `backlog task ask` in round 3, triage and question-doc decisions):** a task comment starting `Q:` plus the `needs-info` label; the answer is a reply comment starting `A:`, which removes the label; anything lasting moves into the description or a decision.
- **groma at `none`:** register-repo symlinks `.groma` to `targets/<repo>/groma`, lists it in `.git/info/exclude`, runs `groma init`, deletes the `AGENTS.md` it wrote; if the repo already tracks `AGENTS.md`, it skips groma and says why. Ask upstream for an outside-repo path.
- **Store registration:** `doctor` registers every store listed in `factory.yml` on each machine.
- **Invocation:** two ways in: the `factory` command for machine operations, skills for thinking work that then call `factory`. `/factory` is the front door: it names the next command and defers to `ask-matt` for upstream flows. Upstream orchestrators stay user-only, so a person starts each flow and agents work inside it. Factory skills are `SKILL.md`, named `factory-<verb>`, with upstream's two-flag pattern. One usage table in `docs/workflow.md`; adapters only add syntax notes.

### Tool facts

> [!warning] Corrected by hands-on checks
> [Hands-on checks](tool-hands-on-checks.md) found that Backlog.md 1.57.4 has **no** `task ask`/`answer`/`promote-answer` (comments instead) and **does** have drafts; the task frontmatter keys are now known. Round 4 replaced `backlog task ask` with task comments.

- **OpenSpec:**
  - the CLI uses the nearest `openspec/` above the working directory; there is no path flag;
  - specs outside the code repo only work through **stores** (beta): a git repo with `openspec/` and `.openspec-store/store.yaml`, registered per machine with `openspec store register`, selected with `--store <id>`;
  - a code repo can opt into a store with `store:` or `references:` in `openspec/config.yaml`;
  - `openspec list --json` and `show`/`status`/`validate --json` exist.
  - Sources: the Fission-AI/OpenSpec README and `docs/stores-beta/user-guide.md`, `docs/cli.md`, `docs/agent-contract.md`. Those docs are marked legacy in favour of openspec.dev/docs, which was not checked.
- **Backlog.md:**
  - `backlog_directory` must be project-relative; paths outside the project are ignored, though a symlink pointing outside is accepted;
  - a "Backlog.md workspace" lists child projects in `projects:`;
  - default statuses are `To Do`, `In Progress`, `Done`, and priorities are stored lowercase;
  - `task list --labels` and `--json` (schemaVersion 1) exist;
  - decisions live in `backlog/decisions/` with statuses proposed, accepted, rejected and superseded;
  - task questions are stored in the task body;
  - the frontmatter key names **are not documented**; the JSON fields include `assignees` (plural), `labels` and `dependencies`;
  - drafts are not defined.
  - Sources: the MrLesk/Backlog.md README, `CLI-INSTRUCTIONS.md`, `ADVANCED-CONFIG.md`.
- **Not installed:** `backlog`, `openspec` and `groma`.

## Open work

1. **Ask the owner about the Pocock findings.** Use the open decisions in `knowledge/research/matt-pocock-skills.md`:
   - Is the factory a thin layer over composable skills rather than a process of its own? This changes the README positioning.
   - Depend on the plugin pinned, fork it, or only borrow ideas?
   - Where does the Pocock per-repo config (`docs/agents/*.md` and the `## Agent skills` block) go at `none`? It must not go in the product repo.
   - Spec format: OpenSpec stays the owner and borrows to-spec's sections, including testing seams, or not?
   - Glossary and ADR locations versus domain-modeling's defaults: point its `domain.md` config at `backlog/decisions/`?
   - Adopt wayfinder (map, frontier, fog, decision tickets) running on Backlog.md? That may replace or shrink the Round 3 decision on question docs.
   - Adopt triage's `ready-for-agent`/`ready-for-human` labels in Backlog.md?
   - Adopt to-tickets' small end-to-end tickets with dependencies instead of one task per change?
   - Use to-questionnaire as the format for asks to other teams?
   - Use the pr skill for PR descriptions, never linking a private spec?
   - Which glossary terms to use for issue tracker, issue and task?
2. **Hands-on checks**, ideally in one scratch session after installing the CLIs, with the owner's OK:
   - Can an OpenSpec store be a **subfolder** of the workspace git repo?
   - Does groma run on a repo while writing its bundle **outside** that repo? What are its bundle layout and frontmatter keys, and how does it represent external dependencies? (Trial plan in org-architecture §6.)
   - What are Backlog.md's **real task frontmatter keys**? Do they match `boards/work.base`'s `status` and `priority`? Check dependencies and assignees (needed for wayfinder claims and frontier queries), how task questions are stored, and what `promote-answer` writes.
   - Can Pocock skills take their config **from context alone**, for example a workspace `CLAUDE.md` pointing at `targets/<repo>/agents/*.md`, with nothing in the product repo?
   - Can Backlog.md support a "Wayfinding operations" section: parent and child tasks, native blocking, claim by assignee?
3. Then apply every decision to the docs on a branch, run `backlog init` and `openspec init`, record the ADRs with `backlog decision`, and create the tasks: index script, first slice, LICENSE.

## Recommendation

Applied on 2026-12-10 (branch `design/apply-review-decisions`) to the README, [conventions](../../docs/conventions.md), [workflow](../../docs/workflow.md), [distribution](../../docs/distribution.md) and `CLAUDE.md`. ADRs are in `backlog/decisions/`; follow-up work is in `backlog/tasks/`. Invocation was settled the same day (TASK-4).
