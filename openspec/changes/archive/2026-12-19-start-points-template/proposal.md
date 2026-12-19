## Why

Sessions that start from something other than a task (a change, a decision, a research doc, a topic) take one to three rounds of `ls` and grep to find it, where one command would do. The workspace `CLAUDE.md` only says how to resume with `factory next` ([session-load audit](../../../knowledge/research/session-load-audit.md)). This repo's own `CLAUDE.md` now has a start-points table (TASK-141); workspaces should get the same.

## What Changes

Decisions: none.

- **Workspace `CLAUDE.md` template.** A start-points table: what to run when given nothing (`factory next`), a task, a change (`factory links change:<name>`), a decision or knowledge doc (`factory links`), a topic (`knowledge/index.md`, `backlog search`), or a registered repo's code (`groma view <id> --plain`). `factory refresh` brings it to existing workspaces.
- The session-start hook adds no table of its own. In a registered repo it prints the workspace `CLAUDE.md`, so the table comes with it (owner, 2026-12-19).

## Capabilities

### New Capabilities

### Modified Capabilities

- `init`: the workspace `CLAUDE.md` it writes has the start-points table.

## Impact

- Templates: `templates/workspace/CLAUDE.md`. No code.
- Testing: the init end-to-end test checks the rendered table.
- Depends on `links-cites` and `next-archive-ready`, so the table describes commands as they behave.
