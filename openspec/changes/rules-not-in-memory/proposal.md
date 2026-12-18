## Why

Agents in some harnesses keep their own memory, stored per machine and per project path. Feedback the owner gives on one machine is saved there and never reaches sessions on another machine or in another harness. On 2026-12-17 the desktop held five memories for the toolkit repo and the laptop none. Three of them were rules every session needed; two were already in `docs/workflow.md` §1 ([TASK-144](../../../backlog/tasks/task-144%20-%20Identify-which-agent-memories-should-move-into-the-factory.md), [the laptop session](../../../knowledge/research/session-load-task-143.md)). Nothing in the workspace instructions tells an agent to write such a rule to a file instead.

## What Changes

Decisions: none.

- **Workspace `CLAUDE.md` template.** Rule 8 ("Nothing lasting lives only in chat") also covers agent memory: a rule or preference the person gives that later sessions need goes in a file the workspace carries (its `CLAUDE.md`, the repo doc in `knowledge/repos/`, a decision), not only in the agent's memory. Memory may keep personal or machine-local facts. `factory refresh` brings the new wording to existing workspaces.
- **Docs.** `docs/workflow.md` §1 "No handoff notes" says the same, and this repo's `CLAUDE.md` gets the same line.
- The matching step in `/factory-retro` (asking whether a session saved memory that should move) belongs to the `retrospectives` change.

## Capabilities

### New Capabilities

### Modified Capabilities

- `init`: the workspace `CLAUDE.md` it writes tells agents to keep lasting rules in the workspace's files, not only in agent memory.

## Impact

- Templates and docs: `templates/workspace/CLAUDE.md`, `docs/workflow.md`, this repo's `CLAUDE.md`. No code.
- Testing: the init end-to-end test that checks the rendered `CLAUDE.md` holds the rule.
- Out of scope: a `factory doctor` check for memories (memory locations are harness specific, so it would belong to an adapter); moving existing memories, which TASK-144 did.
