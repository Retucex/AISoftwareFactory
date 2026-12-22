---
type: research
title: GitHub Copilot CLI as an adapter
description: How Copilot CLI loads instructions, skills and hooks and logs tokens, tried hands-on, and what the adapter does.
status: stable
stage: research
tags: [copilot, adapter, sessions, skills, hooks, usage, stack-agnostic]
repos: []
stale_after: 2027-03-21
sources:
  - title: "Copilot CLI 1.0.129 (npm @github/copilot), run on 2026-12-21"
    resource: https://www.npmjs.com/package/@github/copilot
  - title: "GitHub, Copilot hooks reference, read 2026-12-21"
    resource: https://docs.github.com/en/copilot/reference/hooks-reference
  - title: "GitHub, Copilot CLI command reference, read 2026-12-21"
    resource: https://docs.github.com/en/copilot/reference/copilot-cli-reference/cli-command-reference
  - title: "GitHub, Copilot CLI configuration directory, read 2026-12-21"
    resource: https://docs.github.com/en/copilot/reference/copilot-cli-reference/cli-config-dir-reference
  - title: "GitHub, Copilot CLI plugin reference, read 2026-12-21"
    resource: https://docs.github.com/en/copilot/reference/copilot-cli-reference/cli-plugin-reference
  - title: Codex CLI as the second adapter
    resource: codex-cli-adapter.md
---

## Question

What does it take to use the factory from GitHub Copilot CLI as fully as from Claude Code: skills, workspace context, notices, the footprint `none` guard and usage?

## Method

Copilot CLI 1.0.129 ran with its own `COPILOT_HOME`, against a local mock of an OpenAI-compatible API (`COPILOT_PROVIDER_BASE_URL`, `COPILOT_OFFLINE=true`). The mock recorded each request, so the findings marked **tried** show what a model would receive, and it returned scripted tool calls, so the guard and permissions ran for real. No real model was used: how well a model follows the context is not measured here.

## Findings

### Instructions and context

- **`CLAUDE.md` is read natively**, beside `AGENTS.md`, from the git root and the working folder. A session started in a workspace has its instructions with no setup (tried).
- **`SessionStart` hooks reach the model only as JSON**: `{"additionalContext": "..."}` on stdout. Plain text and Claude Code's `hookSpecificOutput` form are dropped without a word (tried). There is no small output cap: 30,000 characters arrived whole (tried), and the documented limit is 10 MiB.
- User-level hooks go in `~/.copilot/settings.json` (`$COPILOT_HOME`). Under the event names `SessionStart` and `PreToolUse` they take Claude Code's group shape, matchers and field names (`cwd`, `tool_name`, `tool_input`), and need no approval (tried).

### Skills

- **A plugin's skills lose their bare names.** With the factory registered as a plugin marketplace, as for Claude Code, only `/factory:factory-grill` works; `/factory-grill` answers `Unknown command` (tried). Every factory skill and doc names `/factory-<verb>`.
- **`skillDirectories`** in the settings keeps bare names. An entry is a folder of skills or one skill's own folder. `/factory`, `/factory-grill`, `/factory-promote`, `/factory-slice`, `/factory-register`, `/implement`, `/triage`, `/wayfinder`, `/ask-matt` and `/to-questionnaire` all ran typed bare (tried).
- Listing a skills repo's root also loads the skills its `plugin.json` does not publish (`in-progress/`, `misc/`), so the published ones are listed one by one. A forked original is then left out by not listing it.
- `disable-model-invocation` is honored: the model is refused a user-only skill (tried). Folders load in place, so nothing is reinstalled.
- `-p "/factory-grill"` is sent as plain text; slash commands need an interactive session (tried).

### Guard

- `PreToolUse` with matcher `Write|Edit` fires for `create`, `edit` and `apply_patch`; exit 2 denies the call. The model is then told only `hook exited with code 2`, not what the hook wrote on stderr; the reason has to be `permissionDecisionReason` in JSON on stdout (tried).
- The file is in `tool_input.path`, not `file_path`. For `apply_patch` (GPT models) `tool_input` is the patch text itself (tried). The guard as it was let both through.
- **It fails closed**: a hook program that is missing denies every edit (tried). The hook command must pass when its program is gone.

### Reading the workspace

No user-level setting gives every session read access to a folder. Outside the start folder Copilot asks, and can remember the answer for that repo (`permissions-config.json`); in `-p` mode the read is denied unless `--add-dir <workspace>` is passed (tried). Folders under the system temp folder are always allowed.

### Usage

`~/.copilot/session-state/<id>/events.jsonl` holds one `session.usage_record` per model call, with `model`, `inputTokens`, `outputTokens`, `cacheReadTokens` and `cacheWriteTokens`, and `tool.execution_start` for each tool call (tried). `inputTokens` includes the cached parts, read and written: the event schema shipped with 1.0.129 says so, and the per-model totals of 14 real sessions of versions 1.0.15 to 1.0.18 fit it (such as 5 calls with 135k input, 103k of it cached, and a context of 21k at the end). A subagent's calls carry its `agentId` (tried). Those early versions write no `session.usage_record`. That is enough for usage rows ([usage-report.md](../../docs/usage-report.md) §2).

### Versions

Settings moved from `config.json` to `settings.json`. Copilot CLI 1.0.28 (April 2026) documents `config.json`, so it needs `copilot update` first.

> [!question] Guess
> Subagent definitions with a `tier` are not handled: none ships yet. Copilot would take a model per agent from `subagents.agents.<name>.model` in the settings.

## Recommendation

An adapter with `skillDirectories` and the same three hooks, with a JSON form of the two context hooks and a guard that reads `path` and patches. Usage rows come second. The change is [copilot-adapter](../../openspec/changes/copilot-adapter/proposal.md).
