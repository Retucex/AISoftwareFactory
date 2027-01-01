# refresh Specification

## Purpose

Bring a workspace's rendered files up to the current templates without losing local edits (docs/user-guide.md §8).

Code: `groma:refreshcommand`, `groma:rendered`.

## Requirements

### Requirement: Three-way merge
`factory refresh` SHALL compare each rendered file (the workspace `CLAUDE.md` and, per repo at footprint `none`, the docs in `targets/<repo>/agents/`) with the current template, show a diff, and ask; local edits SHALL be merged against the last render recorded in `.factory/rendered`.

#### Scenario: Clean merge
- **WHEN** a person added a rule to `CLAUDE.md` and the template changed other lines
- **THEN** refresh keeps the rule and applies the template's change

#### Scenario: Conflict
- **WHEN** the edit and the template change the same lines and the person applies
- **THEN** refresh writes conflict markers for the person to resolve

### Requirement: Uncommitted files untouched
Refresh SHALL NOT touch a file with uncommitted changes, and SHALL NOT refresh glossaries, `factory.yml` or factory files in a product repo.

#### Scenario: Dirty file
- **WHEN** `CLAUDE.md` has uncommitted changes
- **THEN** refresh skips it and says why

### Requirement: Modes
`--yes` SHALL apply only new files, files with no local edits and clean merges; `--check` SHALL change nothing; both SHALL exit non-zero while a file stays behind.

#### Scenario: CI check
- **WHEN** refresh runs with `--check` and a file is behind its template
- **THEN** it lists the file and exits non-zero

### Requirement: Tracker doc follows the repo doc
Refresh SHALL render each repo's tracker doc from the template of the tool its repo doc names as `tracker:`, with the project in `tracker_project:`, and from the Backlog.md one when it names none. When the toolkit has no template for that tool, or the project is missing or malformed, refresh SHALL fail naming the repo doc, before it changes any file.

#### Scenario: GitHub repo refreshed
- **WHEN** a repo registered with `--tracker github` is refreshed
- **THEN** its tracker doc stays the GitHub one

#### Scenario: Repo registered before trackers
- **WHEN** a repo doc has no `tracker:`
- **THEN** its tracker doc is rendered from the Backlog.md template, as before

#### Scenario: Unknown tool
- **WHEN** a repo doc says `tracker: trello` and a person runs `factory refresh`
- **THEN** refresh fails, names that repo doc and the tools it knows, and changes nothing

### Requirement: Missing boards made
Refresh SHALL make the board of each registered repo at `none` or `specs` that has none, with its default short, and SHALL leave the tasks and decisions on the workspace's board, and that board's prefix, as they are. When a default short is not allowed or is taken, refresh SHALL name the repo and `factory register <path> --prefix`, which makes the board of a repo that is already registered, and go on with the rest. With `--check` it SHALL only list the missing boards.

#### Scenario: Older workspace
- **WHEN** a workspace with the prefix `WS` has `api` at `none` with an open task `WS-4`, and a person runs `factory refresh`
- **THEN** `targets/api/backlog/` exists with the short `API`, and `WS-4` is still on the workspace's board

### Requirement: Repo doc names the board
Where the doc of a repo that has its own board still says, in the words register wrote, that the repo's tasks are on the workspace's board, refresh SHALL have it name the repo's own.

#### Scenario: Older repo doc
- **WHEN** refresh makes the board of `api`, whose doc says its tasks are in the workspace's `backlog/`
- **THEN** the doc says they are in `targets/api/backlog/`
