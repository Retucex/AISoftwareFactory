# footprint-move Specification

## Purpose

Move a registered repo's factory files (specs, glossary, skills' config, playbook, map and board) between the footprints `none`, `specs` and `full`, in either direction.

## Requirements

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

### Requirement: Refused before anything changes
The command SHALL refuse, changing nothing and saying why, when the repo or the workspace has uncommitted changes, when a task of the repo is In Progress, in another worktree or branch included, when the repo has no checkout on this machine, or when the workspace is on another toolkit version, naming `factory refresh`.

#### Scenario: Work in another worktree
- **WHEN** a task of `pilot` is In Progress in another worktree and To Do in the checkout
- **THEN** the command refuses and names the task and the worktree

#### Scenario: Open change nobody works on
- **WHEN** `pilot` has an open change and none of its tasks is In Progress
- **THEN** the move goes on, and the change moves with the specs

### Requirement: Start from the latest default branch
The command SHALL fetch the repo's remote and work from its default branch, and SHALL stop when the fetch fails. With no remote it SHALL work from the local default branch.

#### Scenario: Local branch behind
- **WHEN** a merged pull request changed a spec and the local default branch does not have it yet
- **THEN** the move carries the changed spec

### Requirement: Branch for review
In the product repo the command SHALL put its edits on a new branch, uncommitted, and SHALL NOT commit, push or rewrite history. It SHALL leave its edits in the workspace uncommitted too, and SHALL end by naming the branch and what the person does next.

#### Scenario: Branch prepared
- **WHEN** a move ends
- **THEN** the repo is on the new branch with the edits in its working tree, and every existing branch and the remote are as before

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

### Requirement: Changes made before the finish
When the workspace's copies, or the repo's open tasks or decisions there, changed after a move into the repo was prepared, the finishing run SHALL show the differences and stop, unless the person confirms, or passes `--yes`, that they are carried over.

#### Scenario: Spec edited meanwhile
- **WHEN** a spec in `targets/api/` was edited after the branch was prepared, and the run has no terminal and no `--yes`
- **THEN** it shows the edit, exits non-zero, and the workspace keeps its copies

### Requirement: Skills' config written again
The command SHALL write the skills' config for the new footprint. When a file differs from what the toolkit writes for the old one, it SHALL show the difference and ask before dropping it; without a terminal it SHALL list the files and stop before anything changes. A `playbook.md` SHALL move unchanged.

#### Scenario: Edited standards doc
- **WHEN** the team edited `docs/agents/standards.md` and the command runs without a terminal
- **THEN** it exits non-zero, names the file, and neither the repo nor the workspace has changed

### Requirement: Map follows the footprint
The map SHALL move with the specs, unless a move to `none` is given `--no-map`, which leaves the repo with no map as `factory register --no-map` does. When it enters the repo, groma's block SHALL be added to `AGENTS.md` or `CLAUDE.md` as registering does; when it leaves, that block alone SHALL be removed.

#### Scenario: Block among a team's own rules
- **WHEN** `CLAUDE.md` holds the team's rules and groma's block, and the repo moves to `none`
- **THEN** on the branch `CLAUDE.md` holds the team's rules, unchanged, and no block

#### Scenario: No map wanted
- **WHEN** a repo moves to `none` with `--no-map`
- **THEN** no `.groma` link and no exclude line is added, and the repo doc says `map: none`

### Requirement: Team's tracker kept
A repo whose doc names a `tracker:` other than Backlog.md SHALL NOT move to `full`: the command SHALL refuse and name `specs`. Between `none` and `specs` it SHALL keep its tracker and project.

#### Scenario: GitHub Issues
- **WHEN** a repo with `tracker: github` is given `full`
- **THEN** the command refuses and names `specs`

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
