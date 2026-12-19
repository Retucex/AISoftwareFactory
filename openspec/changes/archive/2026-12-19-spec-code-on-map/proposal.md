## Why

A living spec names the code that builds it on its Purpose's `Code:` line, as groma elements ([conventions](../../../docs/conventions.md) §5.1). Nothing checks those names: the `links` and `view` specs named two elements the toolkit's map did not hold, and it was found only by hand ([retrospective](../../../knowledge/retros/2026-12-17-notices-session.md), finding 10). An element that is not on the map also makes `factory index --review` miss fast-lane tasks that touched that code, without saying so.

## What Changes

Decisions: none.

- **New check.** `factory index` looks up each element on each living spec's `Code:` line, in the workspace's store and each `targets/<repo>/` store, and warns about one its map does not hold. The warning names the spec, the element and both fixes: rescan with `factory map`, or correct the line.
- **A warning only,** even with `--check`, like the other map checks: a map that is behind the code is refreshed by `factory map`, and a spec may be archived before that runs.
- **The same lookup as `factory links`:** an element whose map this workspace cannot read (no map there, or groma not installed) is not reported.
- **One reading of the line.** Index's check and `--review` share the parser, which reads only the `Code:` line, as the `index` spec already says; until now review took any `groma:` name in the Purpose.

## Capabilities

### New Capabilities

### Modified Capabilities

- `index`: warns about a spec's `Code:` element that is not on the map.

## Impact

- Code: `groma:indexcommand`, `groma:linkreview`, and a new class for the check.
- Docs: `docs/conventions.md` §5.1, `docs/user-guide.md`.
- Cost: one `openspec show` per living spec and one `groma view` per element, in parallel; nothing runs in a workspace with no map.
- Testing: unit tests of the line's parser; end-to-end tests of `factory index` with stand-in tools.
- Out of scope: `groma:` references of tasks and Related lists; specs with no `Code:` line; delta specs.
