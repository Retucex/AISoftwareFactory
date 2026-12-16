## Why

`factory.yml` lists each OpenSpec store by id and path. A store from another workspace (a team or org store referenced as read-only context) has no fixed path: each teammate clones it somewhere, so an absolute path works on one machine only (TASK-10, docs/distribution.md §3). Teammates have no way to share a `factory.yml` that references another workspace's store.

## What Changes

The approach is in decision-14.

- A store in `factory.yml` can give `git:` (a clone URL) instead of `path:`, and an optional `ref:` (a branch or tag; the remote's default branch when left out). Own stores (`path: .`) and `targets/<repo>` stores are unchanged.
- For a `git:` store, `factory doctor` takes OpenSpec's registration as the local path: if the id is registered and its folder exists, the store is fine. If the clone's `origin` is not the `git:` URL, doctor warns (TASK-90 decides whether that becomes an error).
- When the id is not registered, doctor offers to clone the store into `${FACTORY_HOME:-${XDG_DATA_HOME:-~/.local/share}/factory}/stores/<id>`, at `ref:` when given, then registers it. When declined, or under `--check`, it names both fixes: the clone, or `openspec store register <folder> --id <id>` for a clone the person already has.
- Doctor fetches each `git:` store's clone and reports how many commits it is behind its ref. This is a warning only. Doctor never pulls, checks out or otherwise changes a clone after cloning it.

> [!question] Guess
> The stores folder sits next to the release folders under `FACTORY_HOME`. Where per-machine factory files live as a whole is open in TASK-89; this change may move with it.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `doctor`: resolves, clones and reports on referenced (`git:`) stores.

## Impact

- Code: `tools/factory/Factory.Cli/Commands/DoctorCommand.cs` (`CheckStores`), `Machine.cs` (the stores folder, next to `ReleaseDir`).
- Docs: distribution.md §3 (the `factory.yml` example and its guess callout), user-guide.md (referencing another workspace's store), `templates/workspace/factory.yml` comment.
- Testing: end-to-end doctor tests on a fixture with a local bare repo as the `git:` URL (no network), covering an existing registration, an origin mismatch, a clone under `--yes`, a clone at `ref:`, `--check` with nothing registered, and a clone behind its ref.
- Out of scope: `factory index`, `links` and `view` reading referenced stores (they read the workspace's own store and `targets/` only; what view shows across stores is part of TASK-89); deciding id clashes (TASK-90) and when cloning with the machine's credentials is acceptable (TASK-91).
