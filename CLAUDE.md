# CLAUDE.md

Guidance for AI agents (Claude or any other) working in this repository. Read [README.md](README.md) for the project's goal and principles; this file covers how to work here.

## What this repo is

The toolkit: a distribution (its own skills, prompts, subagents, tools and templates, plus pinned upstream tools) for taking software through its full lifecycle: ideation, requirements, research, design, build, test, release, operate. There is no application code to build or run yet.

It is also its own workspace (`footprint: full`): research and ideas in `knowledge/`, tasks and decisions in `backlog/`, specs in `openspec/`. It never holds other projects' work. Terms are in [GLOSSARY.md](GLOSSARY.md); use them.

## Rules

1. **Stay stack agnostic.** Do not hard-code a model, vendor, language or infrastructure into shared prompts, skills or templates. If something is stack specific, isolate it and name it as such.
2. **Write markdown.** Research, questions, decisions, plans and status updates go in `.md` files, not only in chat. When the owner gives a rule or preference that later sessions need, write it in a file this repo carries, in the same session: this `CLAUDE.md`, the doc it concerns, or a decision. Your tool's memory stays on one machine, so keep only facts about the person or this machine there. Keep files Obsidian friendly: use relative markdown links only (never wiki-links) and callouts (`> [!note]`).
3. **Follow [docs/conventions.md](docs/conventions.md) and [docs/workflow.md](docs/workflow.md).** Specs and changes go to OpenSpec, tasks and decisions to Backlog.md (`backlog decision`, never `docs/adr/`), and ideas, research and questions are OKF docs with frontmatter (use `templates/`). New frontmatter keys go in the conventions registry first. A proposal opens What Changes with a `Decisions:` line naming the decisions the change builds (or `none`), and each named decision gets `change:<name>` in its Related list (conventions §5.1). When asked to review links, run `factory index --review --json`, read each candidate's items with its `look` commands, then add the link, add a `- no change: <why>` bullet, settle the guess, or leave it; end with what you changed and why you left the rest. Agent-facing text (skills, prompts, `CLAUDE.md` templates, `templates/agents/`, hook output) follows conventions §7.
4. **Track progress in Backlog.md.** Change task status with its CLI; its board is the board. Never hand-edit a board. Every task you create has a description that gives the need and at least one acceptance criterion a reviewer can check; read [templates/task.md](templates/task.md) before writing one. To resume (a new session, or `continue`), run `tools/factory/factory next` first (the checkout's shim, no `eval`: the installed release may predate `next`) and pick up an in-progress task unless told otherwise.
5. **Save tokens.** Read frontmatter or headings before whole files. Prefer `grep`/search over reading many files. Delegate narrow tasks to focused subagents instead of growing one context. Do not paste large files into replies; link them.
6. **Mark guesses.** When you assume something the owner has not confirmed, flag it with a `> [!question] Guess` callout so it is easy to find and resolve.
7. **Work at any scale.** Nothing should assume a solo developer or a large org. Keep defaults simple, and make team, architecture, API-contract and compliance constraints configurable inputs, normally established during requirements gathering. Never add factory files to a repo whose team has not opted in, and never require teammates to adopt the factory to collaborate (see README principle 7).
8. **Ask before irreversible actions** such as deleting files in bulk or publishing anything outside the repo.
9. **Apply the fast-lane test before building a task** ([docs/workflow.md](docs/workflow.md) §2). A task that changes a toolkit requirement (a command's behaviour, an option, an output, a template's rules) is a slice of an OpenSpec change in `openspec/changes/`, labelled with its name; one that changes none (a fix restoring specified behaviour, a refactor, a bump) takes the fast lane. When a requirement-changing task has no change label, promote the change first.
10. **Commit and push straight to `main` in this repo.** No feature branches or pull requests here. This is how this repo works, not a toolkit default: product repos still follow [docs/workflow.md](docs/workflow.md) §7 and their team's channels.
11. **The toolkit's own code is C#.** New code goes in the factory CLI (`tools/factory/Factory.Cli`) or beside it, never in a Node, Python or shell script, also when a script looks quicker to write. Exceptions: `tools/bench` (Node, for now), the small shell files that run before the binary is there or build it (`bootstrap.sh`, `bootstrap.ps1`, `launcher.sh`, the shim, `release/`), and what another tool requires in its own language. Ask the owner before adding another. This is for this repo only: rule 1 still holds for what the toolkit gives other projects.

## Start points

Start from what you are given, read that item, then follow its links. Search or open bodies only when this runs out.

| Given | Start with |
|---|---|
| nothing, or `continue` | `tools/factory/factory next` (rule 4) |
| a task | `backlog task view <id> --plain` |
| a change | `factory links change:<name>` (its specs and tasks), then `openspec show <name> --type change` |
| a decision or knowledge doc | `factory links <decision-n or path>` |
| a topic, no item | [knowledge/index.md](knowledge/index.md) (one line per doc), `backlog search <words> --plain` (tasks) |
| the factory CLI's code | `groma view --plain` (see Tools) |
| how the toolkit works | grep the docs' headings: conventions §2 (where things live), §4 (frontmatter keys), §7 (writing for agents); workflow §2 (fast lane), §9 (what you type) |

## Conventions

- File names: `kebab-case.md`.
- Dates: ISO 8601 (`2026-12-10`).
- One topic per file; link related files rather than merging them.
- A task that changes how a person installs, sets up, registers, starts or runs the factory also updates [docs/user-guide.md](docs/user-guide.md), and has an acceptance criterion saying so. Mark a step not built yet as `planned (TASK-n)` and change it when that task lands.

## Tools

`backlog`, `openspec` and `factory` come from the installed release, not the global `PATH`. Prefix each command with `eval "$(tools/factory/factory env)" &&` (run from the repo root); an agent's shell does not keep env between commands.

### Working on the factory CLI

The factory CLI is a C# native AOT binary (`tools/factory/Factory.Cli`, [decision-6](backlog/decisions/decision-6%20-%20The-factory-CLI-moves-from-shell-to-C-native-AOT-command-by-command.md)). In a checkout, `tools/factory/factory` is a shim that picks which build to run; it holds no commands. Working on it needs the .NET SDK (see `TargetFramework` in `tools/factory/Directory.Build.props`) and a C toolchain for AOT.

- Build: `dotnet publish tools/factory/Factory.Cli` writes `tools/factory/.build/factory`, where the shim looks. The shim refuses a build older than its sources (except for `env` and `version`), so publish again after editing. With no build (a fresh worktree) it borrows the installed release's binary, unless that release predates the command.
- Run your edits: after `factory env`, a bare `factory` is the installed release, not the checkout. For a command whose code you changed, publish, then run `tools/factory/factory <command>`.
- Test: `dotnet test` from the repo root runs the xUnit unit and end-to-end tests (`tools/factory/Factory.Tests`). Set `FACTORY_BIN` to the published binary to run them against the AOT build. `FACTORY_NETWORK_TESTS=1` adds the real install (network; needs the AOT publish).
- Release: the `release` workflow builds the platform binaries and writes their hashes into `factory.lock.yml` (docs/distribution.md §1.2). A real run publishes only after every platform builds and passes its tests, so use `dry_run` first only after changing the workflow, its build container or the platforms.
- Add a command: implement it in `Factory.Cli`, add it to the switch and the `Usage` text in `Program.cs`, and keep code trim-safe (warnings fail the publish).
- Map: this toolkit has its own groma map in `groma/` ([decision-16](backlog/decisions/decision-16%20-%20A-workspace-has-its-own-groma-map-only-when-it-holds-code-of-its-own.md)). Read `groma view --plain` and `groma view <element-id> --plain` before the CLI's code, name the elements a task touches as `groma:<element-id>`, and run `tools/factory/factory map .` after adding, moving or removing a file in `Factory.Cli` or `tools/bench`. The map reads this board and pins a task to the components that own its modified files: while working a task, record each file you change with `backlog task edit <id> --modified-file <path>`, repeating the flag for every entry already there (the flags replace the whole list).

### Working on the factory skills

The factory skills are in `skills/` (`factory-<verb>/SKILL.md`), a Claude Code plugin marketplace (distribution §6). To try a checkout's skills, start Claude Code with `claude --plugin-dir skills`: that copy replaces the installed `factory` plugin for the session, and `/reload-plugins` picks up edits. `claude plugin validate skills` checks the manifests.

### Benchmarks

`tools/bench/` runs real agent sessions on a fixture and checks them ([docs/benchmarks.md](docs/benchmarks.md)). `node --test tools/bench` runs its unit tests (no agent). `node tools/bench/compare.mjs --solution` checks the reference tasks' checks with no agent. `node tools/bench/continue/run.mjs` and `node tools/bench/compare.mjs` run agent sessions and cost money: ask before running more than a smoke run (one trial per task).

The `speed` workflow times the CLI in the background of each push that changes it. Never wait for it. When you start a task, look at the last finished run (`gh run list --workflow speed --limit 3`) and report a failure ([docs/benchmarks.md](docs/benchmarks.md) §5).
