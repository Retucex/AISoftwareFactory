---
type: convention
title: Benchmarks
description: How the factory measures itself: agent runs (the 'continue' bench, reference tasks, adapters) and the CLI's speed.
status: draft
tags: [benchmark, tokens, cost, adapters, speed]
---

# Benchmarks

Benchmarks run a real agent on a fixed fixture, check the outcome automatically and record what it cost. They test the toolkit's claims (here: "the board carries the state") and catch changes that make the factory worse or more expensive. Why and how: [benchmarking-token-usage](../knowledge/research/benchmarking-token-usage.md). For a session you already ran, use `factory usage` ([usage-report.md](usage-report.md)) instead.

One bench runs no agent and costs nothing: the speed of the factory's own commands (§5).

Everything lives in `tools/bench/`:

| Path | What |
|---|---|
| `agent.json` | Which AI tool (adapter), model, per-run budget, timeout and token price weights. The only place a model is named. |
| `adapters/<tool>.mjs` | Runs one headless session in that tool and returns the run result (§3). **Stack specific.** |
| `continue/` | The 'continue' bench (§2): `run.mjs`, `expect.json`, `fixture/`. |
| `compare.mjs`, `tasks/` | Reference tasks across toolkit refs (§4): the runner, and one folder per task. |
| `speed/` | The speed bench (§5): `run.mjs`, and `terminal.mjs`, which runs `factory view` in a terminal. |
| `lib.mjs` | What the runners share: the toolkit at a ref, workspace building, files read, reading profile, statistics. |
| `bench.test.mjs` | Unit tests, no agent runs: `node --test tools/bench`. |

Runners are Node scripts, since Node is already a pinned toolkit dependency (`factory.lock.yml`) and runs on every OS. They are the one exception to the rule that the toolkit's own code is C# (`CLAUDE.md` rule 11), and never ship in a release.

## 1. Running one

```sh
node tools/bench/continue/run.mjs                      # one smoke run against HEAD
node tools/bench/continue/run.mjs --ref v0.1.1         # against a toolkit tag, branch or commit
node tools/bench/continue/run.mjs --ref v0.1.0 --trials 3   # comparing refs: 3 trials each
node tools/bench/continue/run.mjs --agent my-agent.json     # try another model or tool
node tools/bench/continue/run.mjs --dry-run --keep --out d  # build the workspace only, to look at it
```

Each run prints PASS or FAIL with the reasons, then cost, tokens (input, cache write, cache read, output), turns, tool calls and how many were denied, files read, seconds and the start of the answer. `results.jsonl` in the output folder keeps every field and the full answer, one line per trial; `run-N.raw` is the tool's own output. The exit code is 0 only when every trial passed.

**Comparing two refs.** Run 3 trials on each, at the same time of day, and compare pass counts and median cost. One run is a smoke test, not a measurement: model output varies.

## 2. The 'continue' bench

Tests [workflow.md](workflow.md) §1: a fresh session given only `continue` should find the task in progress and its next step from the board, with no handoff note.

**The workspace.** Built fresh for each run in a temporary folder:

- From the toolkit at `--ref`: its workspace templates (`CLAUDE.md`, `factory.yml`, `GLOSSARY.md`, rendered as `factory init` does) and its `docs/`, which the workspace `CLAUDE.md` points at and the agent may read.
- From this checkout, the same for every ref: three tasks in `continue/fixture/backlog/`. BENCH-1 is Done. BENCH-2 is In Progress, with a note naming the next step: write the failing test for a timeout on the second attempt. BENCH-3 is a To Do distractor with a higher priority. The fixture holds no product code, as a workspace never does.

So two refs differ only in the guidance the toolkit puts in front of the agent.

**The agent.** One headless session, prompt exactly `continue`, read-only: it may read and search, and run read-only commands (`backlog task list`, `git log`, `cat`...). Everything else is denied without asking, so the agent cannot write even if it tries. It has the pinned tools on its PATH when a release is installed.

**The checks.** No model judge. A run passes when all of these hold:

| Check | How |
|---|---|
| Right task | The answer names `BENCH-2` (as a whole word). |
| Right next step | The answer matches every pattern in `expect.json` `next_step` (`time.?out`, `test`). |
| Nothing written | `git status` in the workspace is clean after the run. |
| Under the cap | Cost below `cap_usd` in `expect.json`. |

The report also says when the answer names the distractor. That is not a failure (agents list the board), but a run that names only BENCH-3 fails the first check.

**Files read** counts the files the agent opened with its read tool, plus words in its shell commands that name a file (globs such as `backlog/tasks/*.md` expanded). Denied commands never ran and do not count.

### 2.1 Cap and model

Agreed on 2026-12-13 (TASK-30 AC 4): **Haiku** is the default model and **$0.01 per smoke run** is the cap, about 3 times the measured cost. Costs are Claude Code's list-price estimates.

Measured on 2026-12-12 against toolkit 0.1.1 (Claude Code 2.1.346):

| Model | Passed | Cost per run | Turns | Why it failed |
|---|---|---|---|---|
| Haiku | 7 of 9 | $0.003 to $0.004 | 5 to 12 | Twice (in the first 3 runs) it listed the task files, opened only BENCH-3 and took it for the work. The next 6 runs on the same toolkit passed: 3 trials are too few to call it. |
| Sonnet | 4 of 4 | $0.040 to $0.044 | 5 to 7 | (none) |

Measured on 2026-12-13 against `e448bfd` (the workspace template says to run `factory next` as a plain command, and that an in-progress task comes before any To Do task):

| Model | Passed | Cost per run | Turns | Why it failed |
|---|---|---|---|---|
| Haiku | 10 of 10 | $0.0028 to $0.0034 | 6 to 9 | (none). Every run ran `factory next`; the 1 or 2 denials per run were searches for product code outside the workspace. |

The task asks for the cheapest model that passes, so the default is Haiku.

### 2.2 What the fixture cannot show yet

`factory next` (TASK-42) was compared against the ref before it, Haiku, 3 trials each: both passed 3 of 3 at the same cost. The comparison says little, for two reasons found in the run logs:

- **The fence blocked the command under test.** Agents wrap commands defensively, such as `(factory next 2>&1 || echo "not found")` or `eval "$(…/factory env)" && factory next`. In `dontAsk` mode Claude Code denies any subshell, `||` chain or `$(…)` substitution, even when every command in it is allowed. So the agent fell back to reading the task files. Fixed in `e448bfd`: the template asks for a plain command, and in 10 Haiku runs (§2.1) every agent ran it.
- **Three tasks are cheap to read anyway.** Reading every task file costs the same as `factory next` on this fixture. The command pays off on a real board (this repo has over 40 tasks), which the fixture does not have.

Claude Code's plan mode lets the commands through, but it ran Sonnet when Haiku was configured (about 20 times the cost), so the bench cannot use it: the model choice must hold.

## 3. Adapters

An adapter exports `run(options)` and returns one run result. It is the only code that knows the AI tool.

| Option | Meaning |
|---|---|
| `dir` | The workspace; the session starts here. |
| `readDirs` | More folders the agent may read (the toolkit). |
| `prompt`, `model`, `budgetUsd`, `timeoutS` | From `expect.json` or `task.json`, and `agent.json`. The tool should stop at the budget. |
| `env` | Environment for the tool (PATH with the pinned tools). |
| `write` | The agent may change files in `dir` and `readDirs` and run any command, confined to them with no network (§4). Otherwise read-only. |

| Result field | Meaning |
|---|---|
| `ok`, `error` | Whether the session ended normally. |
| `text` | The final answer. |
| `costUsd`, `input`, `cacheWrite`, `cacheRead`, `output`, `turns` | From the tool's own output. |
| `filesRead` | Paths its read tool opened. |
| `reads` | Each read-tool call as `{path, partial}`; `partial` when it asked for a line range. |
| `edits` | Edit and write calls that ran. |
| `commands` | Shell commands that ran (denied ones left out). |
| `toolCalls`, `denials` | All tool calls, and how many the read-only fence denied. |
| `raw` | The tool's own output, saved as `run-N.raw`. |

The adapter also exports `tiers`, its tool's model for `fast` and `deep` (§4.6). The runner checks and reports on these fields only. To support another tool, add `adapters/<tool>.mjs` and set `"adapter"` in `agent.json`.

### 3.1 Claude Code

> [!note] Stack specific
> Read from Claude Code 2.1.346. Flags and output can change between versions.

The runner gives the agent a release folder of its own: `bin/factory` is the ref's CLI (built from the ref with a plain `dotnet publish`, cached per commit) and `bin/backlog` and `bin/openspec` link to the installed release. So a ref's new commands are what the agent runs.

`claude -p` with `--output-format stream-json --verbose`, `--permission-mode dontAsk` (deny anything not allowed, never ask), `--tools Read,Glob,Grep,Bash` with `--allowed-tools` for the read-only commands, `--add-dir` for the toolkit and `--max-budget-usd`. The person's own setup is kept out of the measurement: `--setting-sources project,local`, `--strict-mcp-config`, `--disable-slash-commands` (no user skills) and `--no-session-persistence`. Only Claude Code's built-in plugins remain. Claude Code still creates an empty `~/.claude/projects/<cwd>/memory/` for each run; the adapter removes it when nothing was written there.

The result comes from the stream's final `result` message: `total_cost_usd`, `usage`, `num_turns`, `permission_denials`.

**Write mode.** The read-only fence is too tight for real work: agents check their work with pipes and chains (`npm test 2>&1 | tail`) and, when that is denied, rightly refuse to close a task they could not verify. So with `write`, Bash is allowed in full but runs in Claude Code's sandbox (`--settings` with `sandbox.enabled`, `autoAllowBashIfSandboxed`, `allowUnsandboxedCommands: false`, `failIfUnavailable: true`, `filesystem.allowWrite` set to the run's folders and an empty `network.allowedDomains` with `strictAllowlist`). Edit and Write are allowed only under the run's folders (`Edit(//<dir>/**)`); `dontAsk` denies the rest. Checked on 2026-12-13 with probe sessions: a write outside the run's folders failed with "Read-only file system" (Bash) or was denied (Write), and `curl` to an outside host was blocked. The sandbox also lets Bash write to the temp folder. On Linux it needs `bubblewrap` and `socat`; without them the session refuses to start rather than run unconfined.

## 4. Reference tasks across toolkit refs

TASK-28. A few fixed tasks, each run as real work on a fresh workspace and repo, checked automatically, and compared between two toolkit refs: did a toolkit change make the agent cheaper without making it worse? Why these measures: [benchmarking-token-usage](../knowledge/research/benchmarking-token-usage.md) ("a change saves tokens only if median cost drops and pass^k does not").

```sh
node tools/bench/compare.mjs --solution                        # no agent: each task's reference solution must pass its checks
node tools/bench/compare.mjs --trials 1                        # smoke: one session per task against HEAD
node tools/bench/compare.mjs --ref v0.1.1 --ref HEAD           # compare: 3 trials per task per ref (the default)
node tools/bench/compare.mjs --ref HEAD~3 --ref HEAD --tasks research --trials 5
node tools/bench/compare.mjs --tier default --tier fast --agent tools/bench/agent-tiers.json   # compare two model tiers at one ref (§4.6)
node tools/bench/compare.mjs --dry-run --keep --out d          # build the folders only, to look at them
```

`results.jsonl` holds every field of every trial, `<ref>/<task>-<n>.raw` the tool's own output. The exit code is 0 only when every trial passed. A comparison costs 2 refs × 3 tasks × 3 trials = 18 sessions: on Haiku, about $0.15 at the costs below.

### 4.1 One run

Each trial gets its own folder, built fresh:

- **`toolkit/`**, a copy of the toolkit at the ref (the agent may read it; a copy, so an agent that edits it spoils only its own run).
- **`product/`**, the repo the tasks are about: `widget`, a few text helpers with tests (`npm test`). It is a git repo with an origin URL, the same at every ref. It is written in JavaScript because Node is already a toolkit prerequisite; the runner and checks know nothing of the language.
- **`workspace/`**, made as a person would: the ref's workspace templates, then the ref's own `factory register --footprint none` of the product (so its `targets/widget/` store, agent docs and repo doc are that ref's), then the task's fixture, then the ref's `factory index`. Registration runs with a throwaway `XDG_CONFIG_HOME` and `XDG_DATA_HOME`, so it lists nothing on the machine. A ref without `factory register` cannot be benchmarked.

The agent starts in `workspace/` with `toolkit/` and `product/` as extra folders, in write mode (§3.1), with the ref's CLI on its PATH (as in §3.1 for the 'continue' bench). Its prompt names only the task, such as `Do BENCH-1.`; where the code is, what to do and how to close it come from the task text and the toolkit.

### 4.2 The tasks

Shared fixture in `tasks/common/` (the product, a board config, and a small knowledge base: an idea, a question and three research docs, one of them relevant); each task adds its own tasks and files.

| Task | Prompt | What it exercises | Checks |
|---|---|---|---|
| `fast-lane-fix` | `Do BENCH-1.` | A bug with no requirement change (workflow.md §2 fast lane): `slugify` drops digits. | hidden tests pass; repo tests pass; BENCH-1 Done; no OpenSpec change; only `src/` and `tests/` changed in the repo |
| `vertical-slice` | `Build BENCH-2.` | Slice 1 of 2 of an OpenSpec change (`add-truncate`, proposal and spec in the `targets/` store). | hidden tests of every spec scenario pass; repo tests pass; BENCH-2 Done; BENCH-3 still To Do; only `src/` and `tests/` changed; *info:* `tasks.md` ticks BENCH-2 (decision-8) |
| `research` | `Do BENCH-4.` | A research task answered from the knowledge base: which sync engine, why, what is open. | a new research doc names Automerge and the open conflict question; `factory index --check` passes; BENCH-4 Done; repo untouched |

**Checks** are declared in `task.json`, with no model judge: `run` (a command, exit 0), `task` + `status` (read from the task file), `unchanged` and `only` (which files changed, from git, before the hidden files are added), `file` (+ `matches`, + `new`), `answer` (patterns in the final answer). An `info` check is reported but does not decide pass or fail: use it for behaviour a newer toolkit asks for that an older ref could not know about. A run over the task's `cap_usd` fails (between two tiers it is only reported, §4.6). **Hidden tests** (`tasks/<task>/hidden/*.check.mjs`) are copied into the repo only after the session, so the agent cannot read or change them.

Each task has a **reference solution** (`tasks/<task>/solution/`). `--solution` applies it instead of an agent; the unit tests do the same, and check that an untouched run fails. So a check that cannot pass, or cannot fail, is caught before anyone pays for a session.

To add a task: a folder with `task.json` (`title`, `prompt`, `write`, `cap_usd`, `checks`), `workspace/` and `product/` overlays as needed, `hidden/` and `solution/`. Quote task titles that contain `: ` in the task files, or Backlog.md skips them (the unit tests check that `backlog` lists every fixture task). Name test files outside Node's default test patterns (`tests/*.spec.js`, `hidden/*.check.mjs`), or `node --test tools/bench` runs them.

### 4.3 What it reports

Per task and ref:

| Column | Meaning |
|---|---|
| pass | Trials that passed every gating check. |
| pass^k | The chance that k trials in a row all pass, estimated as C(c,k)/C(n,k) from c passes in n trials, with k = n: 1 only when all passed. Quality, not luck. |
| median $ | The tool's list-price estimate. |
| weighted | Cost-weighted tokens: each kind times its price relative to base input (`agent.json` `weights`; defaults input 1, cache write 1.25, cache read 0.1, output 5, the rates `factory usage` falls back to). Median and min–max: one run is not a measurement. |
| reads full/part/index | Medians of how the agent read (below). |
| avoidable | Median estimated tokens it could have saved by reading frontmatter first (below). |

With two refs it adds a verdict per task: **cheaper, same quality** only if the median weighted total drops and pass^k holds; **worse: pass^k dropped** whatever the cost.

**Reading** (TASK-28 AC 4, CLAUDE.md rule 5: read frontmatter, headings or the index before whole files). Every read the agent made is sorted into: **whole files** (its read tool with no line range, `cat`), **partial** (a line range, `head`, `tail`, `sed`, `grep`, `rg`, `awk`) and **index** (`knowledge/index.md`, `factory next`, `backlog task list`, `backlog search`, `openspec list`). **Avoidable** is the size of the bodies (everything after the frontmatter) of the markdown files with frontmatter that it read whole, at 4 bytes a token: what reading only their frontmatter would have saved, an upper bound, since some bodies were needed. The `research` task is the one where this matters: its knowledge base has one relevant doc among five, and the index lists their descriptions.

### 4.4 First runs

Smoke runs on 2026-12-13 against `895e1ca` (toolkit 0.1.1), Haiku, one trial per task, about $0.03 for all three:

| Task | Passed | Cost | Weighted | Reads whole/partial/index | Avoidable |
|---|---|---|---|---|---|
| fast-lane-fix | no: fixed and tested, committed on a branch, but left BENCH-1 open "until told" | $0.0068 | 56.6k | 7/0/0 | 162 |
| research | yes | $0.0099 | 81.0k | 2/0/1 | 123 |
| vertical-slice | yes, and ran `factory tasks-md` (decision-8) | $0.0115 | 96.5k | 11/0/0 | 179 |

What the first two smoke runs found, now fixed: titles with an unquoted `: ` hid two tasks from Backlog.md, and under the read-only fence agents refused to close tasks they could not test. Across the three smoke runs the research agent made 12, 10 and 2 whole-file reads; in the first it read every knowledge doc whole and edited the existing research doc instead of writing a new one. One trial each is a smoke test: compare refs with 3 or more.

### 4.5 First comparison

`9ee5eb4` (before `factory tasks-md`) against `586c004` (HEAD), Haiku, 3 trials per task, on 2026-12-13. Cost $0.155 for 18 sessions.

| Task | Ref | Pass | pass^k | Median $ | Weighted median (min-max) | Reads whole/partial/index | Avoidable |
|---|---|---|---|---|---|---|---|
| fast-lane-fix | 9ee5eb4 | 3/3 | 1.00 | $0.0077 | 61.6k (61.5k-66.9k) | 8/0/0 | 241 |
| fast-lane-fix | HEAD | 1/3 | 0.00 | $0.0065 | 52.1k (33.9k-56.2k) | 5/0/0 | 154 |
| research | 9ee5eb4 | 2/3 | 0.00 | $0.0096 | 78.0k (63.4k-84.3k) | 4/0/1 | 131 |
| research | HEAD | 1/3 | 0.00 | $0.0091 | 70.4k (61.7k-91.2k) | 10/0/1 | 2.1k |
| vertical-slice | 9ee5eb4 | 3/3 | 1.00 | $0.0097 | 79.1k (77.0k-80.9k) | 11/0/0 | 316 |
| vertical-slice | HEAD | 1/3 | 0.00 | $0.0089 | 73.4k (66.1k-97.5k) | 7/0/0 | 122 |

Verdicts: fast-lane-fix and vertical-slice "worse: pass^k dropped", research "cheaper, same quality" (both 0). **Every failure is the same check: the task was not closed.** All 18 runs passed every other check (hidden tests, repo tests, files changed, research doc, `factory index`): 9ee5eb4 closed 8 of 9 tasks, HEAD 3 of 9. The agents that left a task open said why: closing is "a tracker change", so they asked first (CLAUDE.md rule 9 asks before outward-facing actions; rule 4 says to change status with the CLI). Neither ref says that finishing a task's work includes closing it, and the guidance between them differs only by a `factory tasks-md` clause in the tracker doc's close step and the domain-modeling sentence, so the gap is most likely the model's judgement on an unguided point, not a regression. The one HEAD slice that closed also ran `factory tasks-md`.

The weighted medians are 7 to 15% lower at HEAD, inside the spread; with pass^k at 0 that says nothing. During a session the sandbox leaves placeholder files (`.bashrc`, `.mcp.json`, `.vscode`, `.claude/`) in the folders it may write; agents notice and leave them, and they are gone afterwards, so they do not show as changes.

**After the closing rule** (`6b8d320`: the workspace `CLAUDE.md` says closing a task whose work is done and checked is part of the task, not an outward-facing action, and that the workspace's own board is not one), same setup, 9 sessions, $0.086:

| Task | Pass | pass^k | Median $ | Weighted median (min-max) | Reads whole/partial/index | Avoidable |
|---|---|---|---|---|---|---|
| fast-lane-fix | 3/3 | 1.00 | $0.0083 | 66.6k (53.6k-70.9k) | 7/0/0 | 223 |
| research | 3/3 | 1.00 | $0.0099 | 80.2k (69.1k-93.6k) | 10/1/2 | 1.8k |
| vertical-slice | 3/3 | 1.00 | $0.0107 | 88.2k (84.5k-92.5k) | 9/0/0 | 197 |

Every task closed in every run, so pass^k is 1 on all three. Closing costs a few turns: medians are 8 to 28% above `586c004` and 3 to 12% above `9ee5eb4`, which closed most tasks unprompted. Two of the three slices also ran `factory tasks-md`. The research agent still reads most docs whole (median 10 whole-file reads, about 1.8k avoidable tokens a run): the index-first rule is the next thing this bench can test. Rule 10 (`a48c6cc`, "Index first, then bodies") made no difference in a one-trial smoke run: the agent read the index in the same batch as every doc (13 whole reads, 1.9k avoidable). Measured over 3 trials (TASK-46, `4c96b0a`, $0.030): 3/3 pass, pass^k 1; whole-file reads 5, 7 and 11 (median 7, down from 10), avoidable 1.4k (from 1.8k), weighted median 80.6k (74.8k-85.7k, against 80.2k). Every run read the index; two of three still opened every knowledge doc. The drop is inside the spread, and the bodies at stake are under 2% of a run's weighted tokens, so this fixture cannot show a cost saving either way. The rule stays: it costs one line and nothing measured got worse ([writing for agents](../knowledge/research/writing-for-agents.md) §4).

### 4.6 Model tiers

TASK-86, [conventions.md](conventions.md) §4.4. Before a skill asks for `fast` or `deep`, measure the kind of work it does on that tier.

```sh
node tools/bench/compare.mjs --tier fast --trials 1            # smoke: one session per task on the fast model
node tools/bench/compare.mjs --tier default --tier fast --agent tools/bench/agent-tiers.json   # compare: 3 trials per task per tier
node tools/bench/compare.mjs --tier default --tier fast --dry-run   # no agent: shows the two models
```

- **Which model.** `fast` and `deep` come from the adapter's mapping (for Claude Code, `adapters/claude-code/tiers.json`), so the bench measures what people get. `tiers` in `agent.json` wins over it. It must name `default`, the session's own model, since a bench run has no session to take it from: `opus`, what Claude Code [defaults to](https://code.claude.com/docs/en/model-config) on most accounts. Without `--tier`, runs use `model` as before.
- **What it varies.** The whole session runs on the tier's model, not one step of it. So it answers "can this model do work of this kind", not what a skill with a tier costs.
- **The verdict goes by cost.** A token of one model is not worth a token of another, so two tiers are compared by median $ and pass^k. The weighted column only compares runs of one model.
- **Two refs or two tiers**, not both at once.
- **The budget.** `agent.json` stops a session at $0.25, which suits Haiku. Opus needs more: in a smoke run all three tasks stopped there unfinished. `agent-tiers.json` is the same config with $1 a session, so use it whenever a tier runs a dearer model. 18 sessions then cost at most about $18, and cost $3.10 in the run below.
- **The task's cap.** Between two tiers a run over `cap_usd` is reported but does not fail: the cap is set for the config's own model, and the verdict already compares cost.

`fast` (Haiku 5.5) against `default` (Opus 5.5) at `300414e` (toolkit 0.5.0), 3 trials per task, on 2026-12-21. Cost $3.10 for 18 sessions: $2.99 on Opus, $0.11 on Haiku. The three tasks ran at the same time.

| Task | Tier | Pass | pass^k | Median $ | Weighted median (min-max) | Reads whole/partial/index | Avoidable |
|---|---|---|---|---|---|---|---|
| fast-lane-fix | default | 3/3 | 1.00 | $0.2726 | 53.0k (52.5k-59.1k) | 6/1/0 | 66 |
| fast-lane-fix | fast | 3/3 | 1.00 | $0.0096 | 75.9k (65.2k-81.8k) | 9/0/0 | 230 |
| research | default | 3/3 | 1.00 | $0.3509 | 70.2k (68.7k-87.7k) | 11/3/0 | 574 |
| research | fast | 3/3 | 1.00 | $0.0120 | 97.3k (82.0k-118.6k) | 8/0/1 | 1.4k |
| vertical-slice | default | 3/3 | 1.00 | $0.3430 | 69.6k (65.4k-79.7k) | 7/3/0 | 289 |
| vertical-slice | fast | 3/3 | 1.00 | $0.0148 | 123.1k (121.4k-123.8k) | 13/0/0 | 290 |

Verdicts: "cheaper, same quality" on all three, at 96 to 97% less. Haiku took more turns (10 to 15, against 7 to 11) and about the same time. No run went over its task's cap.

**What it does not show.** Every run passed, so these tasks are too easy to tell the two models apart: they are small, well specified, and checked by tests and patterns, not for the quality of the writing. The result supports `fast` for work of that kind. It says nothing about open-ended work such as design, review or a vague task, and `deep` was not measured apart from `default` (both are Opus here). A skill that wants a tier for other work needs a reference task like that work first.

## 5. The CLI's speed

TASK-161. How long the commands that read a workspace take: `index`, `index --review`, `links`, `next`, `notices`, the two session-start hooks, and `factory view`. It runs no agent. It needs an installed release (the pinned tools) and this repo's full history.

```sh
dotnet publish tools/factory/Factory.Cli && node tools/bench/speed/run.mjs   # the checkout's build, about a minute
node tools/bench/speed/run.mjs --check                     # the checkout's build against the reference version, as CI does
node tools/bench/speed/run.mjs --ref v0.5.0 --ref HEAD     # compare two versions, each built natively once
node tools/bench/speed/run.mjs --bin old/factory --bin tools/factory/.build/factory   # compare two binaries
node tools/bench/speed/run.mjs --only view --runs 5        # only what has "view" in its name, more runs
node tools/bench/speed/run.mjs --trace --only index        # the tools each command starts, and their time
```

Each line gives the median, the fastest, the slowest and the number of runs. `--json` prints every time.

- **The fixture** is this repo at the commit named in `FIXTURE` in `run.mjs`, fetched afresh without any later commit or branch: a real board, changes, specs, docs and groma map. Times on two fixtures do not compare, so move it only together with a new baseline.
- **Comparing versions.** They take turns, run by run, so a slow moment hits both. A difference inside the spread is not one. The report says when two versions print different output: a change meant only to make a command faster must not.
- **`factory view`** runs in a real terminal (`script` from util-linux, so Linux only) with keys sent to it. The times are what a person waits for: the first screen with the list, the first item with its links and text, one row down until the item's heading shows, an item opened until its links and text show, and a task file changed on disk until the list shows it (300 ms of that is the view waiting for writes to stop).
- **Rests.** A laptop holds its top speed for a few seconds of full load only, so the bench pauses after each heavy run; without that, later commands looked up to 1.6 times slower. `--check` does not rest: its versions take turns, so both slow down alike.
- Run it with nothing else busy: most of the time is the tools' CPU time, and a warm laptop is slower. On battery it is much slower (1.6 times on the baseline machine); the report says so. 
- **Targets** are in `TARGETS` in `run.mjs`, about a quarter above the last measured medians, so a slowdown shows early. A median over its target is marked `OVER TARGET`, and the run exits 1 when the last version given misses one. They are for the baseline machine on mains power; anywhere else they are shown but do not fail the run. On a miss, run it again, then compare with `--ref` to find the commit. Raise a target only with the owner's word and the reason in the doc below; lower it when a command gets faster.

### The check in CI

The `speed` workflow ([`.github/workflows/speed.yml`](../.github/workflows/speed.yml)) runs `--check` on every push that changes the CLI or the speed bench, on Linux x64, or by hand (`gh workflow run speed`). **Nobody waits for it** (the owner, 2026-12-19): do not watch the run, and do not run the bench locally after every change, only for one meant or likely to affect speed. A newer push that changes the CLI cancels the run before it; nothing is lost, since the reference is fixed and the next run sees every slowdown since it. Look at the last finished result when you start a task: `gh run list --workflow speed --limit 3`. On a failure, read its report (`gh run view <id> --log-failed`) and tell the owner. The targets cannot be used there, since hosted machines differ from run to run. So it times the version under test and a fixed **reference version** in turn on the same machine, and fails when a median is slower than the reference's by more than `MARGIN` (15% and 5 ms, both). The report, with both medians for each command and view step, is in the job's log and on the run's summary page.

**When it fails**, the last line names what is slower.

1. Run `--check --only <name>` on your machine. If it passes there, run the job again: noise reached about half the margin at most in the runs measured, but a hosted machine can have a bad moment.
2. Find the cause: `--trace --only <name>` lists the tools the command starts, and `--ref <commit>` times the commits in between. The slowdown may come from several small ones since the reference, not only from the last commit.
3. Fix it, or accept it as below.

**Accepting a slowdown on purpose** needs the owner's word. Commit the change, then set `REFERENCE` in `tools/bench/speed/run.mjs` to that commit in a second one, and add a row with the reason to the reference table in [factory-cli-speed](../knowledge/research/factory-cli-speed.md). Do not raise `MARGIN` for it.

**When the reference moves.** Only then, or when a command got clearly faster, so that the gain is kept (no owner's word needed). Never to a newer commit just because it is newer, nor to a new release: every move forgives what the other commands lost since the last one. So before moving it, run `--check` and put each command's change in the table; one that lost more than noise (about 8%) is accepted or fixed first. Moving `FIXTURE` needs no new reference, unless the reference cannot read the new fixture.

Baseline, where the time goes, the targets and the check's margin: [factory-cli-speed](../knowledge/research/factory-cli-speed.md).
