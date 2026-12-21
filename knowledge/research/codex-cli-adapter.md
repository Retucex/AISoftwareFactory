---
type: research
title: Codex CLI as the second adapter
description: How Codex CLI loads instructions, skills and hooks and logs tokens, and how each adapter duty maps onto it.
status: draft
stage: research
tags: [codex, adapter, sessions, skills, hooks, usage, stack-agnostic]
repos: []
stale_after: 2027-03-20
sources:
  - title: "openai/codex source at commit b3c82d4 (main, 2026-12-21; latest release 0.179.0, 2026-12-17), read 2026-12-20"
    resource: https://github.com/openai/codex/tree/b3c82d40669160fdb88c5fe5143876f7998520bc
  - title: "OpenAI, Custom instructions with AGENTS.md, read 2026-12-20"
    resource: https://learn.chatgpt.com/docs/agent-configuration/agents-md
  - title: "OpenAI, Build skills, read 2026-12-20"
    resource: https://learn.chatgpt.com/docs/build-skills
  - title: "OpenAI, Hooks, read 2026-12-20"
    resource: https://learn.chatgpt.com/docs/hooks
  - title: "OpenAI, Plugins, read 2026-12-20"
    resource: https://learn.chatgpt.com/docs/plugins
  - title: "OpenAI, Configuration reference (first 100k characters), read 2026-12-20"
    resource: https://learn.chatgpt.com/docs/config-file/config-reference
  - title: Distribution, sections 5 and 6 (adapter duties)
    resource: ../../docs/distribution.md
  - title: Usage report, section 2 (row formats)
    resource: ../../docs/usage-report.md
---

## Question

TASK-85 builds a second adapter, for OpenAI's Codex CLI, to test the toolkit's stack agnosticism. Before building it: how does Codex get user-level instructions, skills and hooks, where does it log a session and does it record tokens per call? And how does each adapter duty in [distribution.md](../../docs/distribution.md) §5-6 map onto Codex?

All facts were read on 2026-12-20 from the OpenAI docs (the `developers.openai.com/codex/...` pages now redirect to `learn.chatgpt.com/docs/...`; the repo's own `docs/*.md` only link there) and from the `openai/codex` source at commit [b3c82d4](https://github.com/openai/codex/tree/b3c82d40669160fdb88c5fe5143876f7998520bc). The latest stable release was 0.179.0 (2026-12-17). Source paths below are relative to `codex-rs/` in that commit. Nothing was run: Codex is not installed on this machine.

## Findings

### 1. Instructions (AGENTS.md)

- **Global:** in `CODEX_HOME` (default `~/.codex`), Codex reads `AGENTS.override.md` if present, else `AGENTS.md`, and "uses only the first non-empty file at this level" ([agents-md](https://learn.chatgpt.com/docs/agent-configuration/agents-md)).
- **Project:** it starts at the project root (normally the git root; `project_root_markers` changes the markers) and walks **down** to the working folder. In each folder it takes at most one file: `AGENTS.override.md`, then `AGENTS.md`, then each name in `project_doc_fallback_filenames`. Files are joined root first, so nearer files come later and win (same page).
- **Size:** `project_doc_max_bytes` defaults to 32 KiB; past it, later files are cut (same page).
- **`CLAUDE.md` is not read** unless it is listed in `project_doc_fallback_filenames` (same page: "Filenames not on the list are ignored").
- **Config keys:** `developer_instructions` (a string "injected into the session") and `model_instructions_file` (replaces the built-in instructions) exist ([config reference](https://learn.chatgpt.com/docs/config-file/config-reference)). Both are static per config layer, so neither can map a repo to its workspace.
- `CODEX_HOME` moves the whole home (config, global `AGENTS.md`, sessions), e.g. per run (agents-md page).

### 2. Skills and plugins

- **Format:** a folder with `SKILL.md` (`name`, `description` required) and optional `agents/openai.yaml` with `interface`, `policy.allow_implicit_invocation` (default `true`) and `dependencies.tools` ([build skills](https://learn.chatgpt.com/docs/build-skills)). Codex does **not** read `disable-model-invocation` (no hit in the source outside a memory template); `allow_implicit_invocation: false` is its user-only switch, which the factory skills already carry.
- **Where it loads them** (`ext/skills/src/host_roots.rs`): `.agents/skills` in each folder from the working folder up to the repo root, and `<project>/.codex/skills` (repo scope); `~/.agents/skills` and the deprecated `$CODEX_HOME/skills` (user scope); `/etc/codex/skills` (admin); bundled system skills cached in `$CODEX_HOME/skills/.system`; and the skills of enabled plugins. Symlinked skill folders are followed (build skills page).
- **Invocation:** `$<skill>` or `/skills` in the CLI; implicit when the model picks one. Codex reads a `SKILL.md` only when it selects that skill; from 0.176.0 the list it starts with holds only names and locations by default (build skills page). Plugin skills are named `<plugin>:<skill>` (`core-plugins/src/test_support.rs`, the `{plugin_namespace}:{name}` format).
- **Turning one off:** `[[skills.config]]` entries in `~/.codex/config.toml`, each with one selector (`path` to a `SKILL.md`, or `name`) and `enabled = false`; the last matching entry wins (build skills page).
- **Plugins:** a plugin bundles skills, MCP servers and hooks; Codex installs it from a configured marketplace ([plugins](https://learn.chatgpt.com/docs/plugins)). `codex plugin marketplace add <local path | owner/repo | git URL>` and `codex plugin install <plugin>@<marketplace>` (`cli/src/marketplace_cmd.rs`, `cli/src/plugin_cmd.rs`) write `[marketplaces.<name>]` (`source`, `source_type = git | local`) and `[plugins."<plugin>@<marketplace>"] enabled` (config reference).
- **Codex reads Claude Code marketplaces.** A marketplace root is found by any of `.agents/plugins/marketplace.json`, `.agents/plugins/api_marketplace.json`, `.claude-plugin/marketplace.json`, `.cursor-plugin/marketplace.json` (`core-plugins/src/marketplace.rs`), and a plugin by `.codex-plugin/plugin.json`, `.claude-plugin/plugin.json` or `.cursor-plugin/plugin.json` (`exec-server-protocol/src/protocol.rs`, `DISCOVERABLE_PLUGIN_MANIFEST_PATHS`). So the toolkit's `skills/` folder, a Claude Code marketplace, should install as is.
- **Install copies.** Installing from a local source copies the plugin into `$CODEX_HOME/plugins/cache/` (`plugin-materialization/src/store.rs`, `replace_local_plugin_root`; `core-plugin-common/src/installed.rs`). Unlike Claude Code's `directory` marketplace, an upgrade must reinstall.

> [!question] Guess
> That a `[[skills.config]]` `name` selector matches a plugin skill by its namespaced name (`plugin:skill`), so it can switch off a forked upstream original the way Claude Code's `permissions.deny` does. Not read in the source; try it in AC #2.

### 3. Hooks

From the [hooks page](https://learn.chatgpt.com/docs/hooks) unless noted:

- **Events:** `SessionStart`, `SubagentStart`, `PreToolUse`, `PermissionRequest`, `PostToolUse`, `PreCompact`, `PostCompact`, `UserPromptSubmit`, `SubagentStop`, `Stop`, `PreModelRequest`, `PostModelRequest`, `Interrupt`, `SessionEnd`. `SessionStart` has the sources `startup`, `resume`, `clear` (`hooks/src/events/session_start.rs`).
- **Where:** `/etc/codex/hooks.json`, `$CODEX_HOME/hooks.json` (user), a trusted project's `.codex/hooks.json`, inline `[hooks]` in each `config.toml`, enabled plugins (`hooks/hooks.json`), and `requirements.toml` for admins. On by default (`[features] hooks = false` turns them off). Handlers: `command` and `mcp_tool`.
- **Input:** one JSON object on stdin with `session_id`, `cwd`, `hook_event_name`, `model`, `transcript_path`, `turn_id` and event fields (`hooks/src/schema.rs`).
- **SessionStart reaches the model:** plain stdout "is added as extra developer context", as is `hookSpecificOutput.additionalContext`.
- **Output cap: about 2,500 tokens** of model-visible hook output; longer output is written to `<temp>/hook_outputs/<thread>/` and replaced by a head-and-tail preview with the path (`hooks/src/output_spill.rs`, `DEFAULT_HOOK_OUTPUT_TOKEN_LIMIT = 2_500`). Claude Code's cap is 10,000 characters (distribution §5), so about the same size.
- **PreToolUse can block:** `permissionDecision: "deny"`, legacy `decision: "block"`, or exit 2 with the reason on stderr. It fires for shell (`Bash`), `exec_command`, `apply_patch` (matchable as `apply_patch`, `Edit` or `Write`), MCP and local function tools; not for hosted tools. For `apply_patch`, `tool_input` is `{"command": "<the patch text>"}` (`core/src/tools/handlers/apply_patch_tests.rs`), not a `file_path`. The page warns: "Treat tool hooks as a useful guardrail, not a complete enforcement boundary."
- **Trust:** "Non-managed hooks must be reviewed and trusted before they run"; trust is kept per hash, so a new or changed hook is skipped until the person approves it in `/hooks`. `--dangerously-bypass-hook-trust` skips that for one run (also `utils/cli/src/shared_options.rs`).

### 4. Session logs and tokens

- **Where:** `$CODEX_HOME/sessions/YYYY/MM/DD/rollout-<local timestamp>-<thread id>.jsonl` (`rollout/src/recorder.rs`, `precompute_new_rollout_path`); `archived_sessions/` for archived ones (`rollout/src/lib.rs`). A background job compresses rollouts older than **7 days** to `.jsonl.zst` (`rollout/src/compression.rs`, `MIN_ROLLOUT_AGE`). `codex exec --ephemeral` writes none (`exec/src/cli.rs`).
- **Format:** one JSON object per line, `{"timestamp", "ordinal"?, "type", "payload"}` with `type` in snake case: `session_meta`, `response_item`, `event_msg`, `turn_context`, `token_usage_record`, `compacted` and others (`history/src/lib.rs` `RolloutLine`, `history/src/rollout_payload.rs`). `session_meta` holds `id`, `session_id`, `cwd`, `cli_version`, `source` (`cli`, `exec`, `vscode`, `subagent`, ...), `parent_thread_id` and `forked_from_id` (`protocol/src/protocol.rs`, `SessionMeta`).
- **Per call: yes.** Each completed model response writes a `token_usage_record` line (`core/src/session/mod.rs`; persisted by `rollout/src/policy.rs`) with `thread_id`, `turn_id`, `session_id`, `root_turn_id`, `response_id`, `model`, and `usage`, `turn_token_usage`, `thread_token_usage`. Present in releases 0.160.0, 0.170.0 and 0.179.0 (checked by tag).
- **`TokenUsage` fields:** `input_tokens`, `cached_input_tokens`, `cache_write_input_tokens`, `output_tokens`, `reasoning_output_tokens`, `total_tokens`. `input_tokens` **includes** the cached part: Codex's own `non_cached_input()` is `input_tokens - cached_input_tokens` (`protocol/src/protocol.rs`).
- **Running totals:** `event_msg` lines of type `token_count` carry `info.total_token_usage` and `info.last_token_usage` plus rate limits; these are accumulated and can be estimated or replayed (the comment on `RawResponseCompletedEvent`), so the per-response record is the one to count.
- **Headless:** `codex exec --json` prints `thread.started`, `turn.started`, `turn.completed` (with `usage`: input, cached input, cache write, output, reasoning), `turn.failed`, `item.started/updated/completed` (`agent_message`, `reasoning`, `command_execution`, `file_change`, `mcp_tool_call`, ...) and `error` (`exec/src/exec_events.rs`). Usage is per turn, not per call, and there is no cost field.
- **Telemetry:** `otel.exporter` (`otlp-http`, `otlp-grpc`) exists (config reference); not needed for usage rows.

### 5. The repo's earlier notes, checked

| Claim | Where | Verdict |
|---|---|---|
| Codex reads `AGENTS.md` "up the folder tree from the start folder" and from a user-level file | [session-start-folder.md](session-start-folder.md) Guess | **Partly right.** It reads `$CODEX_HOME/AGENTS.md` (or the override) and the files from the project root **down** to the working folder; nothing above the project root. |
| "the per-repo pointer would need either their hook support (if any) or a wrapper" | same | **Settled:** Codex has a user-level `SessionStart` hook whose stdout reaches the model, so no wrapper is needed. Gemini CLI not checked here. |
| "Codex CLI writes session JSONL with token-count events" | [benchmarking-token-usage.md](benchmarking-token-usage.md) prior item 5 | **Confirmed, sharpened.** `token_count` events exist but are running totals; `token_usage_record` lines give each response once with its model. |
| "`~/.codex/sessions` JSONL, `token_count` events (secondary)" | same, tool table | **Confirmed from source**, with two corrections: files sit under `YYYY/MM/DD/`, and after 7 days they are `.jsonl.zst`. |
| Codex telemetry and headless output "not checked" | same, tool table | Now known: OpenTelemetry exporter in config; `codex exec --json` gives per-turn usage, no cost. |

### 6. The adapter duties, mapped

| Duty (distribution §5-6) | Claude Code today | Codex |
|---|---|---|
| Factory skills | `directory` marketplace `factory`, plugin enabled | `codex plugin marketplace add <release>/toolkit/skills` then `codex plugin install factory@factory`, or symlink each skill folder into `~/.agents/skills`. The plugin route copies into the cache, so rerun after an upgrade. |
| Pinned upstream skills | each skills repo that is a Claude Code marketplace | the same marketplaces: Codex reads `.claude-plugin/marketplace.json` |
| Hide forked originals | `permissions.deny Skill(<plugin>:<skill>)` | `[[skills.config]] name = "<plugin>:<skill>"`, `enabled = false` (Guess in §2), or by `path` to the cached `SKILL.md` |
| User-only skills | `disable-model-invocation` | `agents/openai.yaml` `policy.allow_implicit_invocation: false`, already set in the `agents/openai.yaml` of each user-only factory skill |
| Model per tier | a `model` line in the release's skills and subagents | Codex skills have no model key. Subagent roles do: `agents.<name>.config_file` points at a TOML layer that can set `model`; `agents.default_subagent_model` sets the default (config reference). A `tiers.json` for Codex is the owner's choice (decision-13). |
| Context pointer | `SessionStart` hook printing the workspace `CLAUDE.md` | `SessionStart` hook in `$CODEX_HOME/hooks.json`, same `factory hook` command. Within the ~2,500-token cap only (see below). The person must trust it once in `/hooks`. |
| Notices | a second `SessionStart` hook | a second `SessionStart` hook; same reason, a separate output budget |
| Read the workspace | `permissions.additionalDirectories` | no prompt needed to read (see Guess); `--add-dir` / `sandbox_workspace_write.writable_roots` only for writing |
| Session in the workspace | loads the workspace `CLAUDE.md` | loads only `AGENTS.md`: add `project_doc_fallback_filenames = ["CLAUDE.md"]` to the user `config.toml` |
| Footprint `none` guard | `PreToolUse` on `Write|Edit|MultiEdit|NotebookEdit`, reads `tool_input.file_path` | `PreToolUse` on `apply_patch`; read the paths from the patch's `*** Add File:` (and `*** Move to:`) lines in `tool_input.command`. Shell writes are not guarded, as in Claude Code. |
| Usage rows | `Usage/ClaudeCode/` reads `~/.claude/projects` | `Usage/Codex/` reads `$CODEX_HOME/sessions/**/rollout-*.jsonl[.zst]`; one row per `token_usage_record` (below) |
| Bench adapter | `tools/bench/adapters/claude-code.mjs` | `tools/bench/adapters/codex.mjs` around `codex exec --json` (below) |
| Invoking a skill | `/factory-<verb>` | `$factory-<verb>` or `/skills`; as a plugin, `factory:factory-<verb>` |

**Usage row mapping** ([usage-report.md](../../docs/usage-report.md) §2.1): `session` = `session_id`; `agent` = `main` when the record's `thread_id` is the session's root thread, else the `thread_id`; `agent_name` from the subagent thread's `session_meta`; `time` = the line's `timestamp`; `model` = `model`; `input` = `input_tokens - cached_input_tokens`; `cache_read` = `cached_input_tokens`; `cache_write_5m` = `cache_write_input_tokens` (no TTL split); `cache_write_1h` = 0; `output` = `output_tokens`; `kind` = `call`. Tasks from `backlog task edit` in shell calls, as §3.2 does for Claude Code. Start rows: Codex has no Read tool, so every doc read is a shell command and `ShellDocReads.cs` applies as is.

**Bench adapter sketch:** `codex exec --json --ephemeral --skip-git-repo-check -m <model> -s read-only` (or `-s workspace-write --add-dir <dir>` for write tasks) `-C <dir> "<prompt>"`, with its own `CODEX_HOME` so the person's setup stays out. Map `command_execution` items to `commands`, `file_change` items to `edits`, sum `turn.completed.usage` into the token fields, count turns. Gaps against Claude Code's: **no spend cap** (`--max-budget-usd` has no counterpart, so rely on the timeout and one trial), **no cost** in the output (compute from rates), no per-command allowlist like `Bash(git status:*)` (execpolicy `.rules` files are the nearest thing).

> [!question] Guess
> The sandbox lets a session **read** outside the workspace in `read-only` and `workspace-write` modes (the protocol has a "full disk read access" notion, `protocol/src/permissions.rs`), so the workspace is readable with no setting. Not confirmed from the docs (the sandbox page was not read).

> [!question] Guess
> Subagent turns are recorded in their own rollout files (`session_meta.source = subagent`, `parent_thread_id` set) rather than in the parent's. The row mapping above works either way, since each record carries its `thread_id`.

> [!question] Guess
> A bench run with `CODEX_HOME` set to a fresh folder needs the person's `auth.json` copied in to log in (`--ignore-user-config` drops `config.toml` but still uses `CODEX_HOME` for auth, per `exec/src/cli.rs`, and still loads the global `AGENTS.md` and `~/.agents/skills`).

### 7. What Codex cannot do as Claude Code does

- **Install hooks silently.** Each user-level hook waits for the person's trust in `/hooks`, again after every change to it. The adapter must say so, and keep the hook command stable across upgrades (the launcher path already is).
- **Carry a long workspace `CLAUDE.md` in the hook.** The template is 9.7 kB (about 2,400 tokens) before any project text, so a real one passes the ~2,500-token cap and is cut to a preview. The Codex hook should print the pointer and the rule, and tell the model to read the workspace instructions file, or print only the part that fits.
- **Guard shell writes.** Same as Claude Code: `echo > file` through the shell is not seen as a file write.
- **Keep skills in place.** Plugin installs are copies; the symlink route into `~/.agents/skills` keeps them in place but has no plugin namespace and puts factory skills in a folder other tools share.

### 8. Claude-specific assumptions found

| Where | Assumption | Fix |
|---|---|---|
| `templates/workspace/CLAUDE.md`, `InitCommand.cs`, `Rendered.cs` | The workspace instructions file is `CLAUDE.md` | Codex: `project_doc_fallback_filenames`; long term, name it per adapter or write `AGENTS.md` |
| `HookCommand.cs` `SessionStart` | Reads `<workspace>/CLAUDE.md` and prints it whole | Per-tool output budget; print a pointer when it does not fit |
| `HookCommand.cs` `Guard` | Paths from `tool_input.file_path` / `notebook_path` | Also parse `apply_patch` text |
| `AdapterCommand.cs` | Only `claude-code`; `GuardMatcher` is Claude's tool names | A `codex` case writing `~/.codex/config.toml` and `hooks.json` |
| skills (`factory`, `factory-grill`, `-promote`, `-register`, `-landscape`, `-playbook`) | Name the next step as `/factory-<verb>` | Codex types `$factory-<verb>`; distribution §6 allows a syntax note per adapter |
| `Usage/ModelRates.cs` | Anthropic models only (already named stack specific) | OpenAI rates, or an unweighted report for unknown models |
| `tools/bench/adapters/claude-code.mjs` and the runners | A spend cap and a cost from the tool | Codex gives neither |
| `adapters/claude-code/tiers.json` | Tier names map to Claude models | A Codex `tiers.json` |

## Recommendation

Codex covers every duty but two with features it already has: a user-level `SessionStart` hook whose output reaches the model, a `PreToolUse` guard on `apply_patch`, Claude Code marketplaces read as they are, and a per-call `token_usage_record` with model and cache counts. The two gaps are the hook's ~2,500-token budget (print a pointer, not the whole workspace instructions file) and the one-time hook trust step, which the adapter must tell the person about. Build AC #2-#5 on that basis; check the three guesses above hands-on with a real Codex install first.
