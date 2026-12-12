---
type: convention
title: Usage report
description: factory usage reports an agent session's tokens per agent, model and task; the tool-neutral row format adapters write; the Claude Code adapter.
status: draft
tags: [tokens, cost, benchmark, adapters]
---

# Usage report

`factory usage` shows where an agent session's tokens went: per agent (main thread and each subagent), per model and per task, with a cost-weighted total, context size and cache misses. It is the measuring tool behind [CLAUDE.md](../CLAUDE.md) rule 5 and the benchmark (TASK-28). Why these numbers: [benchmarking-token-usage](../knowledge/research/benchmarking-token-usage.md).

```sh
factory usage                       # the newest session started in this folder
factory usage 9205fda7              # a session id, or its start, from any project
factory usage path/to/session.jsonl
factory usage 9205fda7 --rows > rows.tsv   # the rows, for other tools
factory usage --from-rows rows.tsv  # report on rows any adapter wrote ('-' reads stdin)
```

It has three parts, so other AI tools can plug in:

1. An **adapter** per AI tool reads that tool's logs and writes **usage rows** (§2). Only the adapter knows the tool.
2. The **row format** (§1) is the contract. It names no tool.
3. The **report** reads rows only. It knows model price multipliers (§4), which belong to the model vendor, not the tool.

## 1. Report

```text
By agent and model
                                       calls   input   write    read  output weighted peak ctx mean ctx  misses
  main  claude-opus-5-5                   25      52   82.7k   1.45M   27.3k     374k    99.3k    61.2k       -
  Explore: Tiny subagent  claude-haiku-5-5 2       4   17.1k   14.4k   1.01k    27.9k    17.1k    15.8k       -
  side requests  claude-haiku-5-5          -   1.27k       0       0     181    2.17k        -        -       -
```

| Column | Meaning |
|---|---|
| input, write, read, output | Uncached input, cache writes (both TTLs), cache reads, output (thinking included). |
| weighted | Cost-weighted total in units of the model's own base input price (§4). It survives price changes. Units of different models are not one currency; the report says so when a session mixes models. |
| peak ctx, mean ctx | Tokens the model read per call (input + write + read): the driver of cache-read cost and of context rot. |
| misses | Calls that wrote at least 10k tokens to the cache after the same agent sat idle for 5 minutes or more: the context was written again because the cache expired. Count and tokens written. A cold start (an agent's first call) is not a miss. |

**By task** splits calls by the task in progress (§3.2); side requests have no task. **Check against the tool's own totals** compares the transcript with the tool's own running totals, per model, when the adapter has them.

## 2. Row format

Tab-separated, UTF-8, one header line, then one row per model call. Columns are found by name, so their order is free and extra columns are ignored. Tabs and newlines in text fields become spaces.

| Column | Type | Meaning |
|---|---|---|
| `session` | text | The tool's session id. |
| `agent` | text | `main` for the main thread; a stable id per subagent; `side` for side rows. |
| `agent_name` | text | What a person reads: the subagent's type and description. |
| `task` | text | The task in progress, such as `TASK-27`; empty when none. |
| `time` | ISO 8601 UTC | When the call's response came back. Empty for side rows. |
| `model` | text | The model id the API returned. |
| `input` | integer | Uncached input tokens. |
| `cache_write_5m` | integer | Tokens written to a cache with a 5-minute TTL. |
| `cache_write_1h` | integer | Tokens written to a cache with a 1-hour TTL. |
| `cache_read` | integer | Tokens read from the cache. |
| `output` | integer | Output tokens, thinking included. |
| `kind` | `call` or `side` | `call`: one API call seen in a transcript. `side`: usage the tool's own totals count but no transcript entry shows, one row per model. |

A tool without caching writes zeros in the cache columns. A tool without a TTL split puts all writes in `cache_write_5m`.

**Writing an adapter for another tool.** Read the tool's local logs or its telemetry (the research doc lists where Codex CLI and Gemini CLI keep them), count each API response once, and write these rows. `factory usage --from-rows` then reports on them unchanged. An adapter built into `factory` goes in its own folder under `Factory.Cli/Usage/`, like `ClaudeCode/`.

## 3. The Claude Code adapter

> [!note] Stack specific
> Everything in this section is Claude Code's, read from its logs (Claude Code 2.1.3xx, December 2026). The log format is undocumented and may change; the code is `tools/factory/Factory.Cli/Usage/ClaudeCode/`.

### 3.1 Where it reads

- The transcript: `~/.claude/projects/<cwd with every non-alphanumeric character as ->/<session>.jsonl` (`CLAUDE_CONFIG_DIR` replaces `~/.claude`).
- Subagents: `<session>/subagents/agent-<id>.jsonl`, named from `agent-<id>.meta.json` (`agentType: description`). Older versions marked subagent turns `isSidechain` in the main file; those become agent `sidechain`.
- One `assistant` entry per content block, all carrying the same `message.id` and `usage`: the adapter **counts each `message.id` once**. Counting entries instead counts calls two or three times.
- `cost-state`: Claude Code's own running totals per model (`modelUsage`), written when a session ends. A live session has none yet; the report says so.

### 3.2 Tasks

A call belongs to the task in progress when it ran. The adapter sees tasks start and end in the main thread's Bash calls: `backlog task edit <id> -s "In Progress"` starts one, any other status for the same task ends it. A bare number becomes `TASK-<n>`; a prefixed id (`PF-4`) stays as written. Subagent calls take the task in progress at their time. Work done without a status change shows as `(no task)`.

### 3.3 The gap between the transcript and `cost-state`

The research found the deduplicated transcript about 8% below `cost-state` and guessed side requests. Checked on 16 local sessions on 2026-12-12: the gap has three causes, all now handled.

| Cause | Seen as | What the report does |
|---|---|---|
| **Side requests on a small model** (session titles, summaries) | `cost-state` lists `claude-haiku-5-5` with uncached input and output; the transcript has no Haiku call. Up to 121k weighted in one session. | A `side` row per model holds the difference. |
| **Side requests on the main model** | In interactive CLI sessions, extra Opus reads of about one context's size (48k to 64k) with under 10 output tokens each: a short classifier-style call over the cached conversation. 2% to 4% of the session. | Same `side` row. |
| **Interrupted responses** | A call the person interrupted is in the transcript with partial usage, but not in `cost-state`, so the transcript counts more (0.9% in one session). | No side row; a note names the interrupts. The transcript is the better number here: the API read the input. |

> [!question] Guess
> Which feature makes the main-model side calls is not named in the logs. Their shape (one context read, a few output tokens, interactive sessions only) fits a permission or safety classifier. It does not change the numbers: the side row counts them either way.

In sessions with none of these, the transcript and `cost-state` match to the token. So: use the transcript for the per-call shape, and the side rows for what it leaves out. The `cost-state` totals are no longer needed for anything but the check.

## 4. Model rates

The weighted total multiplies each token kind by its price relative to the model's base input price. The table is in `Factory.Cli/Usage/ModelRates.cs`; it is **stack specific** (Anthropic models) and holds only the families measured:

| Models | input | write 5m | write 1h | read | output |
|---|---|---|---|---|---|
| `claude-opus-5*`, `claude-sonnet-5*` | 1 | 1.25 | 2 | 0.05 | 5 |
| other `claude-*` | 1 | 1.25 | 2 | 0.1 | 5 |

Checked against `cost-state` on 2026-12-12: Opus 5.5 at a $4 per million base price gives Claude Code's own dollar figure to the cent. A model with no row is weighed with the fallback (read 0.1x) and the report names it; add its row when using it.
