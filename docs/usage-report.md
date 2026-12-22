---
type: convention
title: Usage report
description: factory usage reports an agent session's tokens per agent, model and task, and how sessions start; the tool-neutral row format adapters write; the Claude Code and Copilot CLI adapters.
status: draft
tags: [tokens, cost, benchmark, adapters]
---

# Usage report

`factory usage` shows where an agent session's tokens went: per agent (main thread and each subagent), per model and per task, with a cost-weighted total, context size and cache misses. It is the measuring tool behind [CLAUDE.md](../CLAUDE.md) rule 5 and the benchmark (TASK-28). Why these numbers: [benchmarking-token-usage](../knowledge/research/benchmarking-token-usage.md).

```sh
factory usage                       # the newest session started in this folder, in either AI tool
factory usage 9205fda7              # a session id, or its start, from any project and either tool
factory usage path/to/session.jsonl
factory usage 9205fda7 --rows > rows.tsv   # the rows, for other tools
factory usage --from-rows rows.tsv  # report on rows any adapter wrote ('-' reads stdin)
factory usage --starts              # how the last 20 sessions of this folder began
```

It has three parts, so other AI tools can plug in:

1. An **adapter** per AI tool reads that tool's logs and writes **usage rows** (§2). Only the adapter knows the tool.
2. The **row format** (§1) is the contract. It names no tool.
3. The **report** reads rows only. It knows model price multipliers (§5), which belong to the model vendor, not the tool.

## 1. Report

### 1.1 One session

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
| weighted | Cost-weighted total in units of the model's own base input price (§5). It survives price changes. Units of different models are not one currency; the report says so when a session mixes models. |
| peak ctx, mean ctx | Tokens the model read per call (input + write + read): the driver of cache-read cost and of context rot. |
| misses | Calls that wrote at least 10k tokens to the cache after the same agent sat idle for 5 minutes or more: the context was written again because the cache expired. Count and tokens written. A cold start (an agent's first call) is not a miss. |

**By task** splits calls by the task in progress (§3.2); side requests have no task. **Check against the tool's own totals** compares the transcript with the tool's own running totals, per model, when the adapter has them.

### 1.2 How sessions start

`factory usage --starts` shows what sessions have in context when they begin and how agents find their way from there, to check whether a change to the instructions or docs helped. The first measurement is the [session-load audit](../knowledge/research/session-load-audit.md).

```sh
factory usage --starts                      # the newest 20 sessions started in this folder
factory usage --starts --sessions 50        # the newest 50
factory usage --starts --since 2026-12-19   # every session started that day (UTC) or later
factory usage --starts --rows > starts.tsv  # the rows (§2.2); --starts --from-rows reads them back
```

With both `--sessions` and `--since`, it reports the newest N of those since the date. A session with no model call is passed over, and does not count towards N.

```text
2026-12-19 16:26  b95aa513-ac7f-4406-be4d-acdbf05d7f47  start context 39.7k
  call 1   Bash: tools/factory/factory next | head -60; echo ----; tools/factory/factory links …
  call 2   Bash: backlog task view TASK-145 --plain; cat templates/workspace/CLAUDE.md; …
  call 3   Bash: grep -rn "CLAUDE.md" tools/factory/Factory.Tests/*.cs | cut -c1-220
  whole    templates/workspace/CLAUDE.md, templates/task.md
  section  docs/workflow.md, docs/conventions.md (2)
```

| Part | Meaning |
|---|---|
| start context | Tokens the session's first model call read (input + write + read). |
| call 1 to 3 | The main thread's first tool calls. A leading `cd` or `factory env` line is left out. |
| whole, section | The docs (`.md` files) the main thread read over the whole session, and how many times when more than once. |

After the sessions come the median and range of the start context, then every doc with the number of sessions that read it and its whole and section reads.

## 2. Row formats

### 2.1 Usage rows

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

### 2.2 Start rows

The rows behind `--starts`, in the same tab-separated form. A session has one `start` row, then its main thread's `call` and `read` rows in order.

| Column | Type | Meaning |
|---|---|---|
| `session` | text | The tool's session id. |
| `time` | ISO 8601 UTC | When the session started, on each of its rows. |
| `kind` | `start`, `call` or `read` | `start`: the first model call. `call`: one tool call. `read`: one read of a doc. |
| `context` | integer | On a `start` row, the tokens that call read; 0 on the others. |
| `tool` | text | The tool used, as the AI tool names it; empty on a `start` row. |
| `extent` | `whole` or `section` | On a `read` row, how much of the doc was read; empty on the others. |
| `text` | text | On a `call` row, what it ran or opened, cut to a readable length; on a `read` row, the doc's path, relative to the session's folder when inside it. |

**Writing an adapter for another tool.** Read the tool's local logs or its telemetry (the research doc lists where Codex CLI and Gemini CLI keep them), count each API response once, and write usage rows, start rows or both. `factory usage --from-rows` (with `--starts` for start rows) then reports on them unchanged. An adapter built into `factory` goes in its own folder under `Factory.Cli/Usage/`, like `ClaudeCode/` and `CopilotCli/`.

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

### 3.4 Session starts

- Sessions are the folder's transcripts, ordered by their first timestamp. Subagents are left out.
- Doc reads are `Read` calls (a section when they have an offset or limit) and what shell calls print: `cat` (whole, or a section when piped into `head`, `tail`, `sed`, `awk` or `grep`), and `head`, `tail`, `sed -n`, `awk` and `grep` on named files (a section).
- A read whose result says the file is missing does not count.
- The shell reading is by name, so it misses a doc named by a glob, a variable, a `find` or a search over a folder. Compare numbers between runs rather than take them as exact.

The shell part is `ShellDocReads.cs`, which any adapter for a tool with a shell can use.

## 4. The Copilot CLI adapter

> [!note] Stack specific
> Everything in this section is GitHub Copilot CLI's, read from logs and the event schema of version 1.0.129 (December 2026). Copilot marks the entry it reads as internal, so it may change; the code is `tools/factory/Factory.Cli/Usage/CopilotCli/`.

- **Where it reads:** `~/.copilot/session-state/<session>/events.jsonl` (`COPILOT_HOME` replaces `~/.copilot`). The first entry, `session.start`, gives the folder the session started in.
- **Calls:** one `session.usage_record` per model call, subagents' calls included. Each has an accounting identity, and the adapter counts each identity once.
- **Input:** Copilot's `inputTokens` includes the tokens read from and written to the cache, by its own schema, so the adapter takes both off. It does not say how long a cache write lives; writes go in `cache_write_5m`.
- **Subagents** are entries with an `agentId`, named from `subagent.started` (`agentName: agentDescription`).
- **Tasks** are found as in §3.2, in the main thread's shell commands.
- **Not there:** side rows and the check against the tool's own totals, since every call has its record; and `--starts`, which reads Claude Code's sessions only.
- **Early versions,** 1.0.15 to 1.0.28 among them, write no usage records. `factory usage` says so for such a session.

## 5. Model rates

The weighted total multiplies each token kind by its price relative to the model's base input price. The table is in `Factory.Cli/Usage/ModelRates.cs`; it is **stack specific** (Anthropic models) and holds only the families measured:

| Models | input | write 5m | write 1h | read | output |
|---|---|---|---|---|---|
| `claude-opus-5*`, `claude-sonnet-5*` | 1 | 1.25 | 2 | 0.05 | 5 |
| other `claude-*` | 1 | 1.25 | 2 | 0.1 | 5 |

Checked against `cost-state` on 2026-12-12: Opus 5.5 at a $4 per million base price gives Claude Code's own dollar figure to the cent. A model with no row is weighed with the fallback (read 0.1x) and the report names it; add its row when using it.
