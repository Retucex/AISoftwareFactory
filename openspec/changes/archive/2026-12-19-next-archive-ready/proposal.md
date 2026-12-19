## Why

`factory next` lists tasks only. A change whose slices are all Done but which is not archived has no task left to point at it, so it never shows in `next`; only `factory index` warns about it. A change just promoted, with no slices yet, is invisible too. Agents resuming with `next` miss both ([session-load audit](../../../../knowledge/research/session-load-audit.md)).

## What Changes

Decisions: none.

- **Ready to archive.** `next` lists each active change that index would report as finished (at least one slice task, all Done), naming `openspec archive <change>`.
- **No slices yet.** `next` lists each active change with no task labelled with its name.
- **`--label`.** It limits both sections too: to the change it names, changes with a slice carrying it, and changes in the store of the repo it names.
- Both are short sections after the tasks. `next` stays task-centric: a change with open slices shows through its tasks' labels, as now.

## Capabilities

### New Capabilities

### Modified Capabilities

- `next`: lists changes ready to archive and changes with no slices.

## Impact

- Code: `next` reuses index's finished-change rule.
- Testing: end-to-end tests for each section.
- Out of scope: listing every active change.
