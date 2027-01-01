## Why

A spec that an active change adds cannot be read in `factory view`. The change links to it as `proposed`, but following the link says it is not in this workspace, and the specs list leaves it out. Someone asked to review new specs finds neither (the owner, 2027-01-01, with the seven first specs of a repo).

## What Changes

Decisions: none.

- **The specs list holds proposed specs** too, with the status `proposed`. A living spec has no status, and one that an active change modifies stays a living spec.
- **A proposed spec's text is the change's delta for it,** under a line that names the change. When several changes propose the same spec, each one's delta is shown.
- **Links to a proposed spec can be followed.**
- **The open command of a proposed spec shows its change,** here and in `factory links`, since `openspec show <spec> --type spec` fails until the change is archived.
- Names and text are read from `openspec/changes/<name>/specs/`: asking `openspec show` for each active change would hold up the first list.

## Capabilities

### New Capabilities

### Modified Capabilities

- `view`: proposed specs are listed and shown.
- `links`: the open command of a proposed spec.

## Impact

- Code: `groma:workgraph`, `groma:workloader`, `groma:workreader`, `groma:itemcontent`.
- Docs: `docs/user-guide.md` (the work view), `docs/conventions.md` §5.2 (one more read of a tool's files).
- Testing: graph, loader and content tests, and one that follows the link.
- Out of scope: showing what an active change modifies in a living spec; `factory links <spec>` finding a proposed spec by its name.
