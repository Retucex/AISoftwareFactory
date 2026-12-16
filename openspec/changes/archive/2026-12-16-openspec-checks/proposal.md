## Why

OpenSpec is the living record of requirements (docs/workflow.md §2), but nothing checks that it is kept. A change can be invalid for weeks, a change whose slices are all Done can sit unarchived so its deltas never reach the living specs, and a task that changes a requirement can be built with no change at all: the fast-lane test ("does it change a requirement?") is written down but read by no one at the moment it matters. The toolkit itself had no specs until TASK-83.1 (knowledge/research/holistic-gap-review.md §7).

## What Changes

Decisions: none.

- `factory index` runs `openspec validate --all --json --no-interactive` in each store it already reads (the workspace's own and each `targets/<repo>/`), and reports each invalid spec or change with its first error. Warnings, failures under `--check`, like the label checks.
- `factory index` reports an active change whose slice tasks (labelled with its name) are all Done, naming the release steps: `factory tasks-md <change>`, then `openspec archive <change>`. A warning only, never a failure: a change may wait for its release on purpose.
- The workspace `CLAUDE.md` template and the Backlog.md tracker doc tell the agent to apply the fast-lane test before building a task: a task that changes a requirement and carries no change-name label is not built; the agent asks (a `Q:` comment and `needs-info`) or the change is promoted first. The toolkit's own `CLAUDE.md` gets the same rule.

> [!note] Why the fast-lane check is in the instructions, not the CLI
> Whether a task changes a requirement is a judgement on its text, which no command can read. The check sits where an agent reads before building: the workspace instructions and the tracker doc that `/implement` reads to fetch a ticket.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `index`: validates each store; reports finished changes not yet archived.
- `init`: the workspace instructions carry the fast-lane test.
- `register`: the Backlog.md tracker doc carries the fast-lane test.

## Impact

- Code: `tools/factory/Factory.Cli/Backlog/LinkCheck.cs` (or a sibling it calls), `IndexCommand.cs`; templates `templates/workspace/CLAUDE.md`, `templates/agents/issue-tracker-backlog.md`; the toolkit's `CLAUDE.md`.
- Docs: workflow.md §2 and §4, user-guide.md §5.
- Existing workspaces get the new template text through `factory refresh`.
- Testing: unit tests on the pure check (rows in, messages out) as for `LinkCheck.Check`; an end-to-end test of `factory index` on a fixture store with an invalid spec and a finished change. Agent text is checked with the reference-task bench where a task covers it (conventions §7).
- Out of scope: running a change's scenarios as acceptance tests before archive (holistic-gap-review §2), and `openspec validate --strict` (a team may opt in later).
