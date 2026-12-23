## Why

`factory view` shows the whole workspace and has no notion of a current repo: `label:` filters tasks only, so someone working in one repo looks through every other's changes, docs and notices. It never reads the board or changes a repo at `specs` or `full` keeps in its checkout, and it fails inside a registered repo ([the idea](../../../knowledge/ideas/view-repo-switch.md), settled with the owner on 2026-12-22).

## What Changes

Decisions: none.

- **A choice of All, Global or one registered repo,** named in the top bar. Every list and count follows it, by the rules of `item-ownership`.
- **Keys:** `R` opens the choices with their open-task counts, `[` and `]` step through them. None of the three is used today.
- **Start:** the repo the person is in, else All; `--repo` picks another. It is not remembered, so the view opens predictably.
- **A chosen repo shows its items and the notices in force there.** Other global items are one key away. Unassigned tasks show only in All.
- **Repos at `specs` and `full` are read from their recorded checkouts,** as `factory next` does, and from the checkout the view runs in when that is one of theirs. IDs are looked up on the item's own board, since two boards can both have a TASK-1.
- **It runs inside a registered repo,** on the workspace that registers it.

## Capabilities

### New Capabilities

### Modified Capabilities

- `view`: the choice of repo, the repos' own boards and stores, and running in a registered repo.

## Impact

- Code: `groma:viewcommand`, `groma:viewapp`, `groma:viewmodel`, `groma:workloader`, `groma:workgraph`, `groma:boardwatch`, `groma:elsewhere`, `groma:itemcontent`, `groma:gromahandoff`, `groma:updates`. `WorkLoader` reads one board and takes a repo's store to be `targets/<repo>/`; both change. `factory links` uses the same join: what it prints stays as it is.
- Docs: `docs/user-guide.md` §6 (the work view), `docs/conventions.md` §5.2.
- Speed: each repo at `full` adds a board to read, and each at `specs` or `full` a store. The first screen must not wait for the other repos: they may be read after it. The `speed` workflow times the view.
- Order: needs `item-ownership` from [global-work](../archive/2026-12-23-global-work/proposal.md).
- Testing: `ViewModel` tests for the choice, and the loader on a workspace with real git checkouts at `none`, `specs` and `full`.
- Out of scope: switching workspaces (TASK-168; decision-18 keeps them apart); choosing several repos at once; `factory links` reading the repos' own boards.
