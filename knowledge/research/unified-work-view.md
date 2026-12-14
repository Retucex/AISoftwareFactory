---
type: research
title: A unified view over Backlog.md, OpenSpec, groma and trackers
description: Should the factory build one TUI or local page over tasks, decisions, specs, maps and issues? Options, links, updates.
status: stable
stage: research
tags: [backlog-md, openspec, groma, bridges, views, factory-cli]
repos: []
tasks: [TASK-55, TASK-56, TASK-57, TASK-58, TASK-59, TASK-60, TASK-61]
stale_after: 2027-03-14
sources:
  - title: backlog 1.57.4 CLI help (task, task edit, decision, doc, browser, mcp) and `task list --json`, run 2026-12-14
    resource: https://github.com/MrLesk/Backlog.md
  - title: Backlog.md 1.57.4 README (browser, export, MCP) and the browser's /api routes, read from the installed package, 2026-12-14
    resource: https://github.com/MrLesk/Backlog.md
  - title: openspec 2.3.0 CLI help (list, show, view, status, archive, workset) and JSON output on the TeensyPilot store, 2026-12-14
    resource: https://github.com/Fission-AI/OpenSpec
  - title: groma 0.8.0 CLI help (view, web, edit, export) and the TeensyPilot bundle, 2026-12-14
    resource: https://github.com/MrLesk/groma.md
  - title: factory index link check (LinkCheck.cs) and factory next (Board.cs)
    resource: ../../tools/factory/Factory.Cli/Backlog
  - title: boards/work.base and conventions §2.6, §4, §5; workflow §3, §4
    resource: ../../docs/conventions.md
  - title: Hands-on checks of Backlog.md, OpenSpec stores and groma
    resource: tool-hands-on-checks.md
---

## Question

Should the factory offer one place, a TUI or a locally served page, that shows a workspace's related items together: Backlog.md tasks and decisions, OpenSpec specs and changes, groma maps, and issues from a team's tracker, linked to each other? If it does, which links can it draw from today's data, and which updates should it offer? Every read and write must go through the owning tool's own commands, never its files, and a tracker is a pluggable source behind a bridge.

## Findings

### 1. Prior art: what each tool already shows

| Tool | Views it has | Machine-readable output | Can write |
|---|---|---|---|
| Backlog.md 1.57.4 | `backlog board` (terminal Kanban), `backlog browser` (local web board with task, doc, decision and milestone pages, drag and drop, edit forms), `browser export` (read-only static site), `backlog mcp` | `task list --json`, `decision list --json` (versioned, `schemaVersion: 1`) | Tasks, decisions, docs, milestones, all through the CLI, MCP or browser |
| OpenSpec 2.3.0 | `openspec view` (terminal dashboard of specs and changes), `workset` (saved sets of folders opened in an editor or agent session) | `list [--specs\|--all] --json`, `show <item> --json`, `status --json` | Archive only; changes and specs are written by agents following `openspec instructions` |
| groma 0.8.0 | `groma view` (terminal map), `groma web` (browser map), `export` (static site) | None: `view --plain` is text | Elements, relations, flows, tags through `add`, `edit`, `accept`, `remove` |
| factory | `factory next` (frontier), `factory index` (knowledge index plus the task and change link check), `boards/work.base` (Obsidian Bases: tasks and open questions) | None of its own yet | Nothing in these tools |

Each tool has a good view of its own items and none shows the others'. The only cross-tool join today is `factory index`'s link check, which reads `backlog task list --json` and `openspec list --all --json` for every store and matches change-name labels (workflow §4). It reports problems; it does not show the joined graph.

The Backlog.md browser has no plugin or custom-view mechanism. Its server exposes an unauthenticated `/api/*` (tasks, decisions, docs, milestones, search, statuses); its own help warns that anyone reaching it can change data and run status-change commands with your account's permissions.

> [!note] Not a rule breach, but worth knowing
> `factory next` reads Backlog.md's task files directly, in the pinned format, to skip Node start-up. It is read-only, so it does not break this task's constraint, but a view that follows the constraint cannot reuse `Board.cs` as is.

### 2. Options compared

| Option | Shows all four sources | Writes through the owning tools | Cost to build and keep | Fits the adoption rule and stack agnosticism | Main risk |
|---|---|---|---|---|---|
| **A. TUI** (new `factory` command) | Yes, by calling each CLI's JSON | Yes, by shelling out to `backlog task edit`, `openspec archive`, `gh issue edit` | High: a TUI framework in the AOT binary (trim-safe), keyboard design, tests | Good: one binary, works over SSH, no server | Duplicates `backlog board` and `openspec view`; the slowest option to build |
| **B. Local web page** (`factory serve`) | Yes, same calls | Yes, same calls, from HTTP handlers | High: a server, a front end, and auth, since it runs commands | Good, but adds a web stack to the toolkit | A local server that runs tool commands is the same hazard Backlog.md warns about: it needs a per-run token and `127.0.0.1` only |
| **C. Extend `backlog browser`** | Only by adding OpenSpec, groma and tracker panes to Backlog.md itself | Backlog.md writes, yes; other tools only if Backlog.md learns to call them | Low for us if upstream accepts it, otherwise a fork | Poor: puts OpenSpec and tracker knowledge into a task tool | No plugin API, so this is an upstream feature request or a fork; a fork breaks the pinned-distribution model (decision-2) |
| **D. Obsidian view** (more Bases) | Tasks, decisions, OKF docs and groma's OKF-shaped files: yes. OpenSpec changes and specs: no frontmatter, so only as file lists. Trackers: no | No: Bases edits frontmatter in place, which bypasses the tools | Very low: `.base` files | Ties the view to one editor; read-only use is fine | Someone edits a property in Obsidian and the tool's metadata drifts (conventions §5 already says "only a view") |
| **E. Read-only `factory` join command** (`factory links <id>`, text and `--json`) | Yes, same calls; no UI | None: it prints the commands that would make each update | Low: `LinkCheck` already loads both sides | Good: plain output any agent, TUI or page can consume later | Less pleasant for people than a board |

### 3. Links: what today's data can resolve

| Link | Where it lives | Readable through the tools today? |
|---|---|---|
| Task to change | change-name label (workflow §4) | **Yes.** `factory index` already joins it across the workspace store and each `targets/<repo>/` store |
| Task to repo | repo-name label | **Yes** |
| Task to map, and between tasks | `parentTaskId`, `map` label, `dependencies` | **Yes**, in `task list --json` |
| Task to knowledge doc | task `references` (paths), doc `tasks:` key | **Yes**, both ways (TASK-30 and TASK-31 use `references`) |
| Idea to change | idea's `change:` key | **Yes** (the TeensyPilot idea has `change: pilot2-flight-core`) |
| Repo to its stores and map | `repos/` doc: `footprint`, `store`, and the `targets/<repo>/` layout | **Yes** at `none` and `full`; **no** at `specs`, because the workspace does not know where the repo is checked out (TASK-10) |
| Active change to the specs it touches | change deltas | **Yes**, `openspec show <change> --json --deltas-only` |
| Archived change to the specs it changed | `openspec/changes/archive/<date>-<name>/` | **No** through the CLI: `show` does not find archived changes (checked on the TeensyPilot store). Only `list --all --json` names them. **Workaround:** read the archive folder's `specs/` names, read-only |
| Spec back to the changes that shaped it | nowhere | **No** |
| Task to tracker issue | issue URL in task `references` (conventions §2.6) | **Partly.** The URL can be matched by host (`github.com/<o>/<r>/issues/<n>`, `dev.azure.com/.../_workitems/edit/<n>`), but no bridge exists yet, so nothing reads the issue's live state, and no task carries one yet |
| Decision to tasks or changes | only in the decision's body text | **No** as data: `decision list --json` has id, title, status, date and `supersededBy`, with no references or labels. **Workaround:** `decision view <id> --json` returns the whole body as `content`, so a fixed `## Related` section can be parsed from it |
| groma element to task, change or spec | nowhere | **No.** groma has OKF tags on elements (`edit --add-tags`) but no JSON output, and the TeensyPilot map holds only `project.md`. **Workaround:** keep the link on our side: the task names the element in `references`, and `groma view <id> --plain` confirms it exists |
| Task across workspaces | different task prefixes (`TASK-`, `PF-`) | **No** link, but IDs never collide, so a future link is unambiguous |

So the task/change/repo/doc core is fully joinable now. Decisions, groma and archived changes are not, but each has a workaround that needs nothing from upstream. Trackers wait for a bridge.

What is missing, and how to close it without waiting on upstream:

1. **Decisions:** a convention that a decision names its tasks and change in a fixed `## Related` section. `backlog decision view <id> --json` returns the body as `content` (checked on decision-1), so the section is read through the tool's own command. Nothing else is needed.
2. **groma:** the link lives on our side. A task names a groma element in `references` (form to be fixed in conventions, for example `groma:<element-id>`), and the reader checks the element with `groma view <id> --plain`. groma never needs to know about tasks.
3. **Archived changes:** read the names under `openspec/changes/archive/<date>-<name>/specs/`. This bends the "commands only" rule for reads only, the same exception `factory next` already makes; every write still goes through the tools. The other way, saving `openspec show <change> --json --deltas-only` somewhere we own before archiving, keeps to the rule but adds a frontmatter key and a release step, so it is not chosen.
4. **Trackers:** the first bridge (none exists yet), with a read contract: given a URL, return title, state and labels as JSON.
5. **Footprint `specs`:** depends on TASK-10 (a path per machine for referenced stores).

Upstream requests (`references` on Backlog.md decisions, `groma view --json`, `openspec show` for archived changes) would remove workarounds 1 to 3 and are worth filing, but nothing waits on them.

### 4. Updates: what each tool's commands support

| Source | Update | Command | Offer in the view? |
|---|---|---|---|
| Backlog.md task | status | `backlog task edit <id> -s <status>` | **Yes**: the most common action |
| | labels (`ready-for-agent`, `needs-info`, a change name) | `--add-label`, `--remove-label` | **Yes** |
| | assignee (claim a decision task, workflow §3) | `-a @name` | **Yes** |
| | priority, ordinal | `--priority`, `--ordinal` | Priority yes; ordinal no (drag and drop is the browser's job) |
| | check an acceptance criterion | `--check-ac <n>` | Maybe; usually an agent's job while building |
| | comment | `--comment <text>` | **Yes** |
| | archive, restore | `backlog task archive`, `restore` | Archive with `wontfix` only, behind a confirmation |
| | title, description, plan, notes, dependencies | `task edit` flags | No: editing text belongs in the browser or an editor |
| Backlog.md decision | status, supersede | `backlog decision edit` | No: decisions change by deliberate writing, not one click |
| OpenSpec change | archive | `openspec archive <name> [--store <id>]` | **No**, not yet: workflow §2.6 says run `factory tasks-md` first, and the CLI's merge is in maintenance mode (upstream points to the archive skill). Show the command instead |
| OpenSpec change | validate | `openspec validate <name>` | **Yes**, it is read-only |
| groma | tags, title, overview | `groma edit <id> --add-tags`, `--title` | Tags only, to make the links in §3 |
| Tracker issue (GitHub) | labels, close, reopen, comment | `gh issue edit --add-label`, `gh issue close`, `gh issue comment` | **Not in v1**: bridges are link only (conventions §2.6); writing would extend the bridge contract |
| Tracker issue (Azure DevOps) | state, fields | `az boards work-item update --id <n> --state <s>` | Same |

> [!question] Guess
> The GitHub and Azure DevOps commands come from those CLIs' documentation; they were not run here, because this toolkit has no team tracker to run them against.

### 5. Who would use it

Today the factory has one adopter, one personal workspace (`personal-factory`, one registered repo) and the toolkit's own board. Backlog.md's browser already serves everything this toolkit tracks; the TeensyPilot workspace adds one change, four specs and an empty groma map. The view pays off once a workspace has several repos, a team tracker and live maps, which is the "whole team" level of the adoption path (conventions §2.4). Nothing in the backlog targets that level yet.

The owner still wants the view early (2026-12-14): building it sooner means it gets tested on real work sooner, starting with this toolkit's own board and `personal-factory`.

## Recommendation

**Build a TUI (option A) on Terminal.Gui, over a read-only join (option E).** The owner chose the TUI over a local web page on 2026-12-14: it fits the terminal-first workflow, needs no server and so carries none of option B's security hazard, and Terminal.Gui is C#, the factory CLI's language (decision-6). Terminal.Gui v2's project file sets `IsAotCompatible` and `IsTrimmable` and its repo ships a native AOT example, but v2 is still in beta (`v2.0.0-beta.1` in the local checkout). So the order is:

1. **`factory links <id>`** (TASK-56, option E): a task ID, change name, spec id or knowledge doc, text by default and `--json`, printing the item and its neighbours from §3. It reuses `LinkCheck`'s loaders, and every read goes through `backlog` and `openspec` JSON. Agents get the join at once, and the TUI is a front end over the same model, not a second join.
2. **Close the link gaps** (TASK-59) with the workarounds in §3: the decision `## Related` section, groma element IDs in task `references`, and the read-only archive exception, each written into conventions first and then read by `factory links`.
3. **Spike Terminal.Gui under native AOT** (TASK-57), in parallel with 1: does it publish trim-clean with the factory's settings, how much does it add to the binary, and does the TUI go into the `factory` binary or a second one.
4. **The TUI itself, read-only first** (TASK-60): a list of tasks, changes and decisions, and a detail pane showing an item's links from the join. Then **updates** (TASK-61), from the "Offer in the view?" column of §4, each one run through the owning tool's command.
5. **Keep the views people already have:** `backlog browser` for editing task text, `openspec view`, `groma web`, and `boards/work.base` as a read-only Obsidian table. Note in conventions §5 that Bases must not be used to edit task properties.
6. **Drop B and C.** C stays off the table unless Backlog.md gains a plugin API.
7. **No tracker writes** until a bridge contract v2 is decided, alongside the first bridge.
8. **File the upstream requests** (TASK-58) when convenient; nothing above waits on them.
