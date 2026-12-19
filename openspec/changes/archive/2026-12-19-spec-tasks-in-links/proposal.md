## Why

A spec's links stop at the changes whose deltas touch it. The tasks that built it are one hop further, so answering "which tasks shaped this spec?" takes a `factory links` call for each change.

## What Changes

Decisions: none.

- **A spec links to its changes' tasks.** `factory links spec:<id>` and the view's spec pane list each task labelled with a change that touches the spec, active or archived, and name that change.
- **Relation `task`, with a `via` field.** In `--json` the link has the existing relation `task` and a new field `via` with the change's name; text output and the view show `via <change>`. A reader that filters on `task` gets these too, with nothing to learn. A task labelled with two such changes is listed once for each.
- **`schemaVersion` stays 1:** a field is added, none renamed or removed.
- **Nothing is stored.** The link is derived on each read from two joins that exist: the task's change label, and the change's spec deltas. Relabelling a task or archiving a change moves it.

## Capabilities

### New Capabilities

### Modified Capabilities

- `links`: a spec's links include its changes' tasks.
- `view`: the same in a spec's links.

## Impact

- Code: `groma:workgraph`, `groma:linkscommand`, `groma:viewmodel`.
- Docs: `docs/user-guide.md` §6.
- Testing: unit tests of the graph and the view's link line; an end-to-end test that relabels a task and sees the link move.
- Out of scope: the reverse link, from a task to the specs its change touches.
