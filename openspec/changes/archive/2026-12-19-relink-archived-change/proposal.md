## Why

`openspec archive` moves `openspec/changes/<name>/` to `openspec/changes/archive/<date>-<name>/`, and every task whose documentation names a file of the change still points at the old path. Nothing reports it: `factory index --check` passes. It happened to each change taken through on TeensyPilot and was fixed by hand each time ([onboarding on TeensyPilot](../../../knowledge/research/onboarding-slice-teensypilot.md), findings 3 and 12).

## What Changes

Decisions: none.

- **`factory relink <change>`**, run after `openspec archive`, points the documentation links of the board's tasks at the change's archive folder. It writes through `backlog task edit`, takes `--repo` and `--workspace` as `factory tasks-md` does, and finds the board the same way, so it works from a repo at `full` or `specs`.
- **A command of its own**, not a wrapper around `openspec archive`: archiving stays OpenSpec's, with its own prompts and options, and a change archived long ago can still be relinked.
- **Index reports** a task's documentation path that does not exist, naming `factory relink <change>` when the path is in a change that was archived. A warning only, even with `--check`, so a board with old tasks does not start failing CI.
- **The release commands** that index, next and the work view print end with `factory relink <change>`.
- **When to archive** is settled in `docs/workflow.md` §2: on the change's branch, in its last pull request, where the change lives in the product repo; after the last slice merges otherwise.

## Capabilities

### New Capabilities

- `relink`: tasks' documentation links follow an archived change.

### Modified Capabilities

- `index`: reports a task's documentation path that does not exist.

## Impact

- Code: a new command beside `groma:tasksmdcommand`, sharing how it finds the board and the stores; `groma:board` reads a task's documentation; a new check run by `groma:indexcommand`.
- Docs: `docs/workflow.md` §2, `docs/conventions.md` §5.2 (index reads task files, since `backlog task list --json` gives no documentation), `docs/user-guide.md`, the `factory` skill.
- Testing: end-to-end tests with stand-in tools, and one that archives a change with the stand-in `openspec` and finds no stale link.
- Out of scope: a task's `references`, which may name files since deleted on purpose; links inside documents.
