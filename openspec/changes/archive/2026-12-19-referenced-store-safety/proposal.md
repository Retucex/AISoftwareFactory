## Why

OpenSpec registers one clone per store id on a machine. When two workspaces give one id to different repos, `factory doctor` in the second only warns, says "All good", and agents then read the other organisation's specs ([store id clashes](../../../knowledge/research/store-id-clashes.md)). Doctor also clones a referenced store under `--yes` with the machine's git credentials and nobody's agreement, and contacts each store's remote even under `--check` ([cloning referenced stores](../../../knowledge/research/cloning-referenced-stores.md)).

## What Changes

Decisions: decision-19, decision-20.

- **A clone of another repo fails doctor.** It names both URLs and the fixes, and says nothing about that clone's freshness. The SSH and HTTPS forms of one repo count as the same.
- **BREAKING: `--yes` no longer clones a referenced store.** Doctor clones only after a person answers yes in a terminal; otherwise it prints the commands. `--yes` still registers local stores.
- **`--check` fetches nothing**, so it contacts no store's remote.

## Capabilities

### New Capabilities

### Modified Capabilities

- `doctor`: the rules for referenced stores: origin, cloning and freshness.

## Impact

- Code: `groma:doctorcommand`, and the URL comparison it now shares with `factory register`.
- Docs: `docs/distribution.md` §3, `docs/user-guide.md`.
- Testing: end-to-end tests with local bare repos; no network.
- Out of scope: a `clone: never` key, until a team needs it (decision-20).
