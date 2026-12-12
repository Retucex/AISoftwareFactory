---
type: research
title: Benchmarking the factory and token usage
description: What to measure in a factory run, where token numbers come from, how to compare versions, when to clear.
status: draft
stage: research
tags: [benchmark, tokens, cost, context, sessions]
repos: []
stale_after: 2027-03-11
tasks: [TASK-25, TASK-27, TASK-30]
sources:
  - title: "Primary: Claude Code docs, Monitoring (OpenTelemetry metrics and events), read 2026-12-11"
    resource: https://code.claude.com/docs/en/monitoring-usage
  - title: "Primary: Claude Code docs, Manage costs effectively (/usage, /clear, /compact)"
    resource: https://code.claude.com/docs/en/costs
  - title: "Primary: Claude Code docs, Headless mode (claude -p, --output-format json)"
    resource: https://code.claude.com/docs/en/headless
  - title: "Primary: Claude Code docs, Plugin evals (claude plugin eval)"
    resource: https://code.claude.com/docs/en/plugin-evals
  - title: "Primary: Claude API pricing (cache multipliers per model)"
    resource: https://platform.claude.com/docs/en/about-claude/pricing
  - title: "Primary: Anthropic, Effective context engineering for AI agents"
    resource: https://www.anthropic.com/engineering/effective-context-engineering-for-ai-agents
  - title: "Primary: Anthropic, Demystifying evals for AI agents"
    resource: https://www.anthropic.com/engineering/demystifying-evals-for-ai-agents
  - title: "Primary: Anthropic, Maximizing the value of your Claude Code sessions"
    resource: https://claude.com/blog/maximizing-the-value-of-your-claude-code-sessions
  - title: "Primary: Gemini CLI telemetry docs"
    resource: https://github.com/google-gemini/gemini-cli/blob/main/docs/cli/telemetry.md
  - title: "Primary: Inspect AI, Setting limits (token_limit, epochs)"
    resource: https://inspect.aisi.org.uk/setting-limits.html
  - title: "Primary: Chroma, Context Rot technical report (2025)"
    resource: https://research.trychroma.com/context-rot
  - title: "Primary: local Claude Code session logs, 14 sessions 2026-12-10 to 12 (Opus 5.5, Claude Code 2.1.345), measured 2026-12-11"
    resource: ~/.claude/projects/
  - title: "Secondary: ccusage, community CLI over local agent logs"
    resource: https://github.com/ryoppippi/ccusage
  - title: "Secondary: Recca Tsai, Does a long Claude Code session waste tokens? (2026-04-13)"
    resource: https://recca0120.github.io/en/2026/04/13/claude-code-session-cost-cache-misconception/
  - title: "Secondary: OpenAI community forum, token usage per Codex task"
    resource: https://community.openai.com/t/how-can-we-clearly-see-token-usage-per-codex-conversation-task-especially-in-codex-web/1381431
---

## Question

The factory is meant to save tokens ([CLAUDE.md](../../CLAUDE.md) rule 5), but nothing measures it. How do we benchmark a factory run so that changes to skills, prompts and workflow can be compared, and when should a session clear or compact its context?

## Prior knowledge (unverified)

> [!question] Guess
> Written from memory on 2026-12-11, before any search. Each item is checked in [Findings](#findings).

1. **Claude Code session logs.** Each session is a JSONL file in `~/.claude/projects/<escaped-cwd>/<session-id>.jsonl`. Each assistant entry has `message.usage` with `input_tokens`, `output_tokens`, `cache_creation_input_tokens` and `cache_read_input_tokens`. Subagent turns are marked as sidechains (`isSidechain`), possibly in a separate folder.
2. **Claude Code commands.** `/cost` shows the session's token cost (useful mainly on API billing); `/status` or `/usage` shows plan limits. `/context` shows what fills the window.
3. **Claude Code OpenTelemetry.** `CLAUDE_CODE_ENABLE_TELEMETRY=1` plus standard `OTEL_*` exporter variables emits metrics such as `claude_code.token.usage` and `claude_code.cost.usage`, and events per API request with token counts.
4. **ccusage.** A community CLI that reads the JSONL logs and reports usage per day, session or month, with estimated cost.
5. **Other tools.** Codex CLI writes session JSONL with token-count events; Gemini CLI has OpenTelemetry and `/stats`; Aider prints tokens and cost per message. Most tools expose per-request usage because the model APIs return it.
6. **Prompt caching.** Each turn resends the whole context. Cache reads cost about 10% of normal input; cache writes about 125% (5-minute TTL) or 200% (1-hour TTL). So a long session's cost per turn grows with context size, but mostly at the cache-read price.
7. **Clearing and compacting.** `/clear` drops the context, so the next turn pays to write the cache for the system prompt and `CLAUDE.md` again. `/compact` (or auto-compact near the window limit) replaces history with a summary. Long contexts also lower quality ("context rot"), so clearing can pay off in quality, not only in tokens.
8. **Benchmarking agents.** Public benchmarks (SWE-bench, Terminal-Bench) use fixed tasks with automatic pass/fail checks. Model output is nondeterministic, so runs are repeated and reported as a mean with spread, or pass@k / pass^k. Quality is checked by tests, by rubrics, or by an LLM judge.
9. **Reusable tools.** Inspect AI (UK AISI), promptfoo, and Anthropic's skill-creator (benchmark with variance) can run repeated evals; `claude plugin eval` may run eval suites for plugins.

## Findings

### Prior knowledge checked

| # | Verdict | What the sources say |
|---|---|---|
| 1 | **Confirmed, with additions** | Logs are where stated. Subagents write their own files in `<session-id>/subagents/agent-*.jsonl` (plus a `.meta.json`). One API response spans several JSONL entries (one per content block), so usage must be **deduplicated by `message.id`** or it is counted two or three times. A `cost-state` entry holds Claude Code's own running totals (cost, API and wall time, lines changed, usage per model). |
| 2 | **Corrected** | The costs page documents `/usage` (estimated cost, API and wall duration, code changes, usage by model, cache reads and writes; main conversation only, resets on `/clear`) and `/context`. It does not mention `/cost` or `/stats`. Costs are client-side estimates at list price. |
| 3 | **Confirmed** | `claude_code.token.usage` (`type` = input, output, cacheRead, cacheCreation) and `claude_code.cost.usage`, with attributes `model`, `session.id`, `query_source`, `agent.name`, `skill.name`, `effort`. Events `claude_code.api_request` (tokens and cost per call) and `claude_code.subagent_completed`; beta traces carry `agent_id` and `parent_agent_id`. Not passed to child processes. |
| 4 | **Confirmed, wider** | ccusage now reads the logs of Codex, OpenCode, Amp and others as well. |
| 5 | **Partly confirmed** | Gemini CLI: `gemini_cli.token.usage` and `gemini_cli.api_response` over OpenTelemetry (primary). Codex: `token_count` events in `~/.codex/sessions` JSONL (secondary sources only). Aider and `/stats` not checked. |
| 6 | **Corrected** | Writes are 1.25x (5 min) and 2x (1 h), but on Opus 5.5 and Sonnet 5.5 a cache read is **0.05x**, not 0.1x; other models stay at 0.1x. Claude Code on this machine wrote only 1-hour cache entries. |
| 7 | **Confirmed, sharpened** | The docs: "`/clear` costs nothing", and `/compact` "reads the conversation it summarizes, so compacting a large context is itself a large request". Measured: after `/clear` about 19k tokens of system prompt were still a cache hit; only about 16k were written again. |
| 8 | **Confirmed** | Trials per task because output varies; pass@k (at least one of k succeeds) and pass^k (all k succeed); code, model and human graders; track tokens, turns and latency on the same fixed task bank; "20-50 simple tasks drawn from real failures is a great start". |
| 9 | **Confirmed** | `claude plugin eval` runs suites of prompts with regex, tool-use and model-rubric graders, compares against a no-plugin baseline and can gate CI. Inspect AI has `epochs` (repeats with a mean reducer) and `token_limit`. promptfoo not checked. |

### What to measure

| Metric | Why |
|---|---|
| Tokens per task: input, cache write, cache read, output, each separately | They are priced 1x, 2x, 0.05x and 5x input on Opus 5.5, so a raw total hides what changed. Report a **cost-weighted total** (in base-input units, so it survives price changes) next to the raw counts. |
| Same, per stage and per subagent | Shows where a skill change moved the cost; subagents are separate log files and an OpenTelemetry `agent.name`. |
| Peak and mean context per call | The driver of cache-read cost and of context rot. |
| Cache misses (writes of a large context mid-session) | Measured below as the single largest avoidable cost. |
| API calls (turns) and wall time | Effort proxies; wall time includes the human. |
| Human interventions (prompts after the first, corrections) | A cheaper run that needs more steering is not cheaper. |
| **Outcome quality** | Pass or fail of the task's own checks (tests, `factory index --check`, acceptance criteria met), plus a rubric score from a model grader calibrated by a human. Report cost only next to quality: cost per passed task. |

### Where the numbers come from

Stack agnostic: every tool that calls a model API gets per-call usage back, and the good ones log it locally or emit OpenTelemetry. The factory needs one adapter per tool that turns that into the same per-call rows (model, input, cache write, cache read, output, session, agent).

| Tool | Local logs | Telemetry | One-shot runs |
|---|---|---|---|
| Claude Code | `~/.claude/projects/<cwd>/<session>.jsonl`, `subagents/`; `cost-state` totals | OpenTelemetry metrics, events, beta traces | `claude -p --output-format json` returns `total_cost_usd`, usage, session id |
| Codex CLI | `~/.codex/sessions` JSONL, `token_count` events (secondary) | not checked | not checked |
| Gemini CLI | not checked | OpenTelemetry `gemini_cli.token.usage` | not checked |
| Any of these | ccusage reads many tools' logs | | |

**Tried on real sessions (Claude Code).** A script over 14 local sessions (this repo, the personal workspace, TeensyPilot) worked from the JSONL alone. Two lessons for the adapter:

- Deduplicate by `message.id`; sidechain subagents live in their own files.
- The deduplicated transcript sum came to $4.48 for one session against $4.89 in its `cost-state` entry, with all 106 main-thread requests accounted for. The extra cache reads and input are probably side requests that leave no transcript entry.

> [!note] Checked 2026-12-12 (TASK-27)
> The gap has three causes: side requests on a small model (titles, summaries), short classifier-style side calls on the main model, and interrupted responses, which the transcript logs and `cost-state` leaves out. `factory usage` puts the first two in side rows and notes the third; see [usage-report.md](../../docs/usage-report.md) §3.3.

What the sessions cost, in Opus 5.5 base-input units (list-price estimates; this account is on a plan):

| Session kind | Sessions | Cost each | Output | Cache write | Cache read |
|---|---|---|---|---|---|
| Long (40 to 106 calls, mean context 78k to 99k) | 4 | $2.27 to $5.13 | 26% to 34% | 23% to 40% | 33% to 45% |
| Short (9 to 37 calls, mean context 37k to 90k) | 10 | $0.30 to $1.95 | 13% to 41% | 35% to 69% | 13% to 36% |

A cold start (`/clear`, then `start task-25`) was about 35k tokens of context on the first call, and loading the task, workflow and template took about 20k more.

### A repeatable benchmark

Worth building, small:

1. **Reference tasks.** A few fixed slices on a small fixture repo pinned to a commit, each with an automatic check (tests pass, `factory index --check`, files exist) and a short rubric. Start with the factory's own real runs (a fast-lane fix, one vertical slice, one research task), not a public benchmark: SWE-bench measures the model, not the toolkit.
2. **Runs.** Headless (`claude -p --output-format json`), from a fresh clone, same model and effort, 3 to 5 trials per task per toolkit version. Report the median and spread of cost-weighted tokens, and pass^k for quality.
3. **Comparison.** Same tasks against two toolkit versions (git refs). A change "saves tokens" only if median cost drops and pass^k does not.
4. **Nondeterminism.** Repeats, medians and spread; never compare single runs. Anthropic also reports pass rates moving with time of day, so run both versions in the same window.

Reuse before building: `claude plugin eval` for per-skill checks (does the skill trigger, does it follow its steps, with a no-plugin baseline); Inspect AI if a tool-neutral harness is ever needed. The factory only needs the reference tasks, a runner script and the usage adapter.

### When to clear context

The sources disagree. Anthropic's blog says to `/clear` between tasks; the costs page calls `/clear` free. A practitioner post (Recca Tsai) argues that with cache reads at a 90% discount, frequent clearing often costs more. None of them measured both ways, so the sessions above were replayed.

**Method.** For each long session, simulate one `/clear` at each prompt boundary. Every later call then carries the context at that boundary, less a 40k cold-start baseline and 20k of re-read task context, at the cache-read price. The clear costs 16k + 20k rewritten at the 1-hour write price.

**Results.**

| Session | Best single clear, Opus 5.5 (read 0.05x) | Same at read 0.1x (other models) |
|---|---|---|
| 2c5732c8 ($4.48) | saves $0.04 (1%) | saves $0.36 (8%) |
| a184a77b ($5.13) | saves $0.09 (2%) | saves $0.47 (9%) |
| e45d80db, dda22186 | nothing | $0 and $0.12 |

**Cache misses cost more.** In a184a77b the session was resumed twice after idle gaps longer than the 1-hour TTL (169 and 331 minutes). Each time, the whole context was written again: 44k and 76k tokens at 2x, about $0.96, or 19% of the session. A `/clear` at that point would have cost about $0.29 each time.

**What that means.**

- On token cost alone, clearing mid-task barely matters at current cache prices. Clearing at task boundaries is still right, for two reasons. The board and docs already carry the state (see [session-handoffs](session-handoffs.md)). And context rot (Chroma; Anthropic's "attention budget") lowers quality as context grows. Quality was not measured here.
- The big avoidable cost is **resuming a large context after the cache expired**.
- `/compact` is not a saver: it is one large request over the whole context, then a rewrite of the summary. It is for a single task that is about to hit the window, not for task boundaries.

> [!question] Guess
> The 20k re-read cost comes from one cold start (this session). The quality benefit of clearing is assumed from the sources. Both get measured by the benchmark's clear-versus-continue runs.

## Recommendation

1. **Adopted in [workflow.md](../../docs/workflow.md) §1** (2026-12-11), after "No handoff notes":

   > **When to clear.** Start a fresh context (a new session, or `/clear` in Claude Code) at task boundaries: the board carries the state, and a smaller context keeps quality up. Always start fresh rather than resume when coming back after the prompt cache has expired (for Claude models, 5 minutes by default and 1 hour on some setups), because resuming rewrites the whole context. Do not clear in the middle of a task, and do not compact to save tokens: compaction is itself a full-context request. Compact only when one task is about to fill the window.

2. **Built a usage report** (TASK-27, `factory usage`, [usage-report.md](../../docs/usage-report.md)) for the Claude Code adapter (per session, task and subagent, cost-weighted, from JSONL plus `cost-state`), with the per-call row format kept tool-neutral so other adapters can feed it.
3. **Build the benchmark**: reference tasks on a fixture repo, a headless runner with repeats, and a comparison across toolkit versions. Use it to measure clearing against continuing, for quality as well as cost.
4. **Use `claude plugin eval`** for skill-level regression checks instead of building one.

Follow-up tasks: TASK-27 (usage report), TASK-28 (benchmark, after TASK-27), TASK-29 (clear versus continue, after TASK-28).
