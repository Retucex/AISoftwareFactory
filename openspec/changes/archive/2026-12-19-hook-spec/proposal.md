## Why

No living spec covers `factory hook session-start` and `factory hook guard`. Their behaviour is only in [decision-5](../../../backlog/decisions/decision-5%20-%20Claude-Code-sessions-get-the-workspace-context-from-a-user-level-hook.md), [decision-9](../../../backlog/decisions/decision-9%20-%20domain-modeling-is-redirected-at-footprint-none-by-instructions-not-by-patching-it.md) and [distribution](../../../docs/distribution.md) §5, so nobody can tell a fix from a requirement change there ([retrospective](../../../knowledge/retros/2026-12-17-notices-session.md)).

## What Changes

Decisions: none.

- **A `hook` spec written from today's code.** No behaviour changes. Decision-5 and decision-9 were built before this repo used changes, so neither is built here.
- **Notices stay where they are.** The `notices` change is archived, and its hook requirement reads well beside the notices it prints; the new spec's Purpose points to it.

## Capabilities

### New Capabilities

- `hook`: the Claude Code hooks that give a session its workspace context and keep factory files out of a repo at footprint `none`.

### Modified Capabilities

## Impact

- Code: none. The spec describes `groma:hookcommand`.
- Testing: the behaviour is covered by `AdapterTests`.
- Out of scope: what `factory adapter claude-code` writes to the settings; hooks for other AI tools.
