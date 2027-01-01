## ADDED Requirements

### Requirement: Board moves whole
When a move changes where the board is, the command SHALL carry the whole `backlog/` folder, finished and archived items included, and SHALL change no ID and no prefix. Documentation paths and `groma:` references of its open tasks SHALL be updated through Backlog.md to resolve in the new place. Tasks and decisions of the repo on the workspace's board SHALL stay there, and the output SHALL name the open ones.

#### Scenario: Full to none
- **WHEN** `pilot`, at `full`, has an open `PIL-14` and 13 finished tasks, and moves to `none`
- **THEN** `targets/pilot/backlog/` holds all 14 with the same IDs

#### Scenario: Older workspace
- **WHEN** `api` moves to `full` and the workspace's board has an open `WS-4` labelled `api`
- **THEN** `WS-4` stays on the workspace's board, and the output names it

#### Scenario: Prefix already used
- **WHEN** `pilot`'s board has the prefix `TASK`, as the workspace's does, and moves to `none`
- **THEN** the board keeps its prefix, and the output warns that the two boards share it

## MODIFIED Requirements

### Requirement: Move to another footprint
`factory footprint <repo> <none|specs|full>` SHALL move the repo's specs, open changes and archive, glossary, skills' config, playbook and map to where the footprint given keeps them, and to or from `full` its board. Afterwards the repo doc, the workspace's stores and this machine's store list SHALL say the same, and `factory doctor` and `factory index --check` SHALL pass.

#### Scenario: Full to none
- **WHEN** a person moves `pilot` from `full` to `none` and merges the pull request
- **THEN** the default branch of `pilot` holds no `openspec/`, `backlog/`, `groma/`, `GLOSSARY.md` or `docs/agents/`, and the workspace holds their content in `targets/pilot/`, its board included

#### Scenario: Specs to full
- **WHEN** a person moves `api` from `specs` to `full`
- **THEN** the repo gains the board from `targets/api/backlog/`, and its `openspec/` stays as it was

#### Scenario: Unknown repo
- **WHEN** no repo has the name given
- **THEN** the command fails and names the registered repos

### Requirement: Files leaving the repo
When the move takes files out of the repo, the new footprint SHALL hold as soon as the command ends, whether or not the branch is merged.

#### Scenario: Before the merge
- **WHEN** `pilot` was moved to `none` and its pull request is still open
- **THEN** `factory next` in `pilot` lists the tasks of `targets/pilot/backlog/`, and the guard refuses new factory files

### Requirement: Files entering the repo
When the move takes files into the repo, the footprint and the workspace's copies SHALL stay as they are until the same command is run after the merge. That run SHALL check that the default branch holds the files, set the footprint and remove the workspace's copies. Given the repo's present footprint, the command SHALL drop a move that was not finished.

#### Scenario: Not merged yet
- **WHEN** the person runs the command again before the merge
- **THEN** it says the files are not on the default branch, and changes nothing

#### Scenario: Merged
- **WHEN** the person runs it after the merge
- **THEN** the repo doc has the new footprint, and what moved is gone from `targets/<repo>/`, which after a move to `specs` holds only the board

#### Scenario: Given up
- **WHEN** a move of `api` from `none` to `full` was prepared and a person runs `factory footprint api none`
- **THEN** the prepared move is forgotten, and the output names the branch the person can delete

## REMOVED Requirements

### Requirement: Open tasks recreated
**Reason**: the board moves whole, so no task is recreated.
**Migration**: Tasks still on an older workspace's shared board stay there and are named.

### Requirement: Decisions recreated
**Reason**: the board moves whole, decisions included.
**Migration**: Decisions still on an older workspace's shared board stay there and are named.

### Requirement: Old numbers updated
**Reason**: no number changes in a move.
**Migration**: None: numbers replaced by earlier moves stay recorded in `.factory/renumbered`.

### Requirement: Numbers in the workspace's docs after a move to full
**Reason**: no number changes in a move.
**Migration**: None.
