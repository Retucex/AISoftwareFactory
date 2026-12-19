## Why

The TASK-141 audit measured how sessions start (start context, which docs agents read and how, first calls) with a throwaway script over Claude Code transcripts ([session-load audit](../../../knowledge/research/session-load-audit.md)). Checking whether a change such as the start-points table helped needs the same numbers again. `factory usage` reports one session's tokens and has no spec.

## What Changes

Decisions: none.

- **Baseline spec.** A `usage` spec recording what `factory usage` does now ([docs/usage-report.md](../../../docs/usage-report.md)): one session's report by agent, model and task; the row format; adapters writing rows.
- **Session-start report.** `factory usage --starts` reports, over the last 20 sessions of the current folder (`--sessions N`, `--since DATE`): each session's start context (input tokens of its first call), the docs it read, whole or by section, and its first tool calls; then totals per doc.
- The report's format names no tool; the Claude Code adapter is the only reader for now.
- A final slice runs the report over 20 sessions after `start-points-template` lands and records the result against the baseline in the audit doc.

## Capabilities

### New Capabilities

- `usage`: token usage of agent sessions, and how sessions start.

### Modified Capabilities

## Impact

- Code: `Factory.Cli/Usage/` (a new report and adapter rows for tool calls).
- Docs: `docs/usage-report.md`.
- Testing: unit tests on recorded transcripts; an end-to-end test of `--starts`.
