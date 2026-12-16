## Why

Once a change is archived, its proposal is the record of why the specs it touched say what they say. Today the factory cannot show it: `factory view` shows "OpenSpec does not show an archived change" in the text pane, and `factory links` points an archived change at `openspec list --archived`, which only lists names. The cause is upstream: `openspec show` (2.3.0, checked 2026-12-16) finds no archived change, by name or by its dated folder, and conventions rule 4 has the factory read OpenSpec through its commands.

## What Changes

Decisions: none.

- A new read-only exception row in conventions §5.2: `factory view` reads the files of an archived change (`proposal.md`, `design.md`, the delta `specs/*/spec.md`) under `openspec/changes/archive/<date>-<name>/`, because `openspec show` does not find archived changes. These files are author-written markdown, not a tool-internal format, and an archived change is frozen. The row is retired when OpenSpec gains a command that shows an archived change.
- `factory view`'s text pane, for an archived change, shows its proposal, then its design if there is one, then each delta spec under a heading naming the spec. A folder with none of these shows a short note.
- `factory links` (and `--json`) gives an archived change's `open` as the workspace-relative path of its `proposal.md`, as it does for a knowledge doc, so agents and scripts can read it. The field's meaning ("run it, or for a file, its path") is unchanged, so `schemaVersion` stays 1.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `view`: shows an archived change's text.
- `links`: an archived change opens at its proposal's path.

## Impact

- Code: `tools/factory/Factory.Cli/Work/WorkGraph.cs` (the archived folder reaches `WorkItem`, and its `Open`), `Work/ItemContent.cs` (the text).
- Docs: conventions.md §5.2, user-guide.md §6.
- Testing: unit tests on `ItemContent` against a fixture archive folder (with and without design and specs, and empty), and on `WorkItem.Open` for an archived change in the workspace store and in a `targets/<repo>/` store.
- Out of scope: showing archived changes in `openspec show` upstream; any write to archived changes.
