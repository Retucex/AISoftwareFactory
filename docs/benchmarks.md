---
type: convention
title: Benchmarks
description: How the factory measures itself with real agent runs: the 'continue' cold-start bench, its fixture and checks, the agent config and adapters.
status: draft
tags: [benchmark, tokens, cost, adapters]
---

# Benchmarks

Benchmarks run a real agent on a fixed fixture, check the outcome automatically and record what it cost. They test the toolkit's claims (here: "the board carries the state") and catch changes that make the factory worse or more expensive. Why and how: [benchmarking-token-usage](../knowledge/research/benchmarking-token-usage.md). For a session you already ran, use `factory usage` ([usage-report.md](usage-report.md)) instead.

Everything lives in `tools/bench/`:

| Path | What |
|---|---|
| `agent.json` | Which AI tool (adapter), model, per-run budget and timeout. The only place a model is named. |
| `adapters/<tool>.mjs` | Runs one headless session in that tool and returns the run result (§3). **Stack specific.** |
| `continue/` | The 'continue' bench (§2): `run.mjs`, `expect.json`, `fixture/`. |
| `bench.test.mjs` | Unit tests, no agent runs: `node --test tools/bench`. |

Runners are Node scripts, since Node is already a pinned toolkit dependency (`factory.lock.yml`) and runs on every OS.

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
| `prompt`, `model`, `budgetUsd`, `timeoutS` | From `expect.json` and `agent.json`. The tool should stop at the budget. |
| `env` | Environment for the tool (PATH with the pinned tools). |

| Result field | Meaning |
|---|---|
| `ok`, `error` | Whether the session ended normally. |
| `text` | The final answer. |
| `costUsd`, `input`, `cacheWrite`, `cacheRead`, `output`, `turns` | From the tool's own output. |
| `filesRead` | Paths its read tool opened. |
| `commands` | Shell commands that ran (denied ones left out). |
| `toolCalls`, `denials` | All tool calls, and how many the read-only fence denied. |
| `raw` | The tool's own output, saved as `run-N.raw`. |

The runner checks and reports on these fields only. To support another tool, add `adapters/<tool>.mjs` and set `"adapter"` in `agent.json`.

### 3.1 Claude Code

> [!note] Stack specific
> Read from Claude Code 2.1.346. Flags and output can change between versions.

The runner gives the agent a release folder of its own: `bin/factory` is the ref's CLI (built from the ref with a plain `dotnet publish`, cached per commit) and `bin/backlog` and `bin/openspec` link to the installed release. So a ref's new commands are what the agent runs.

`claude -p` with `--output-format stream-json --verbose`, `--permission-mode dontAsk` (deny anything not allowed, never ask), `--tools Read,Glob,Grep,Bash` with `--allowed-tools` for the read-only commands, `--add-dir` for the toolkit and `--max-budget-usd`. The person's own setup is kept out of the measurement: `--setting-sources project,local`, `--strict-mcp-config`, `--disable-slash-commands` (no user skills) and `--no-session-persistence`. Only Claude Code's built-in plugins remain. Claude Code still creates an empty `~/.claude/projects/<cwd>/memory/` for each run; the adapter removes it when nothing was written there.

The result comes from the stream's final `result` message: `total_cost_usd`, `usage`, `num_turns`, `permission_denials`.
