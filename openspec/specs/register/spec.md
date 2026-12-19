# register Specification

## Purpose

Tell a workspace about a product repo: where it is, its footprint, and where its specs and tasks live (docs/conventions.md §2.3).

Code: `groma:registercommand`, `groma:repos`.

## Requirements

### Requirement: Workspace chosen
`factory register <repo>` SHALL list this machine's workspaces and ask which one, suggesting the default; `--workspace` SHALL name one without asking and `--yes` SHALL take the default.

#### Scenario: Default taken
- **WHEN** a person runs `factory register --yes <repo>`
- **THEN** the repo is registered in the first workspace of the machine list

### Requirement: Repo name
The repo's name SHALL be its folder name in lowercase kebab-case unless `--name` gives another, and SHALL be used for its `repos/` doc, its `targets/` folder, its OpenSpec store id and its label.

#### Scenario: Mixed-case folder
- **WHEN** the folder is `TeensyPilot`
- **THEN** the repo is registered as `teensypilot`

### Requirement: Footprint decides where files go
Register SHALL write, at footprint `none` (the default), only in the workspace: the store `targets/<name>/` listed in `factory.yml`, its `GLOSSARY.md`, the skills' config in `targets/<name>/agents/` and `knowledge/repos/<name>.md`, changing in the repo only `.git/info/exclude` and the `.groma` symlink it lists. At `specs` it SHALL write the repo doc in the workspace and `openspec/`, `GLOSSARY.md` and `docs/agents/` in the repo; at `full` also `backlog/` and a tracker doc.

#### Scenario: Footprint none
- **WHEN** a person registers a repo with no `--footprint`
- **THEN** `git status` in the repo shows no change

### Requirement: Nothing overwritten
Register SHALL NOT overwrite an existing file, SHALL refuse a repo that a workspace on this machine has already registered, and SHALL warn when the repo has no `origin` remote, since sessions find the workspace by its URL.

#### Scenario: Registered twice
- **WHEN** a person registers a repo that another workspace on this machine registered
- **THEN** register refuses and names that workspace

#### Scenario: No origin
- **WHEN** the repo has no `origin` remote
- **THEN** register still registers it and warns to set `resource:` in the repo doc once it has one

### Requirement: Fast-lane test in the tracker doc
The Backlog.md tracker doc that register writes SHALL tell the agent, where it fetches a ticket to build, to apply the fast-lane test before building, as the workspace instructions do.

#### Scenario: Implement fetches a ticket
- **WHEN** `/implement` reads the tracker doc to fetch a ticket that changes a requirement and has no change-name label
- **THEN** the doc tells it to ask with a `Q:` comment and `needs-info` instead of building

### Requirement: Map set up and scanned
When groma is installed, register SHALL set up the repo's map (`targets/<name>/groma/` at `none`, reached through the `.groma` symlink; `groma/` in the repo otherwise), add each scanner `groma scanner discover` recommends at exactly the version the lockfile's `scanners` section pins, and run a first `groma scan`, then set back any scanner the scan moved off the lockfile's version, and pass on each error a scanner reports.

#### Scenario: C# repo at footprint none
- **WHEN** a person registers a repo with C# projects and groma is installed
- **THEN** `targets/<name>/groma/` lists `@groma/scanner-csharp` at the lockfile's version, the scan has run, and `git status` in the repo shows no change

#### Scenario: Scanner not pinned
- **WHEN** `groma scanner discover` recommends a scanner the lockfile does not list
- **THEN** register does not add it, and names it in its output

#### Scenario: Scanner fails on a file
- **WHEN** a scanner reports an error during the first scan (as the cpp scanner does on an X-macro it cannot parse)
- **THEN** register prints the scanner's message, says the file can be added to that scanner's `exclude` in the map's `config.json`, and still succeeds

### Requirement: Scanner versions held
Register SHALL set `automaticUpdates` to `false` in the map's `config.json`, changing nothing else in the file, so groma's background updates do not move a scanner off the lockfile's version (decision-15).

#### Scenario: Map set up
- **WHEN** register sets up a map
- **THEN** the map's `config.json` has `automaticUpdates: false`, and its other settings as groma wrote them

### Requirement: groma's AGENTS.md undone at footprint none
At `none`, register SHALL remove the `AGENTS.md` that `groma init` writes into the repo, or restore a tracked `AGENTS.md` to its committed content.

#### Scenario: Repo already tracks AGENTS.md
- **WHEN** the repo tracks an `AGENTS.md` and is registered at `none`
- **THEN** `git status` in the repo shows no change

### Requirement: Registers without groma
When groma is not installed, register SHALL skip the map, say so, and still succeed.

#### Scenario: groma missing
- **WHEN** groma is not installed
- **THEN** register succeeds without a map and says to run `factory map <name>` once groma is installed

### Requirement: Task template in the tracker doc
The Backlog.md tracker doc that register writes SHALL point to the toolkit's `templates/task.md` for what a task holds, and SHALL keep a create command that works without the toolkit.

#### Scenario: Teammate without the factory
- **WHEN** a teammate with no factory installed reads the tracker doc of a repo at footprint `full`
- **THEN** its create command is enough to create a task on the board

### Requirement: Decisions in the domain doc
The `domain.md` that register writes SHALL say where the repo's decisions are read and where new ones are recorded: at `full`, the Backlog.md board in the repo; at `none` and `specs`, the board of the workspace. At `full` it SHALL name `backlog decision list --plain` and SHALL NOT mention `docs/adr/`.

#### Scenario: Footprint full
- **WHEN** a person registers a repo at `full`
- **THEN** its `docs/agents/domain.md` names `backlog decision list --plain` for reading decisions, sends new ones to the repo's board, and does not mention `docs/adr/`

#### Scenario: Footprint specs
- **WHEN** a person registers a repo at `specs`
- **THEN** its `docs/agents/domain.md` sends new decisions to the workspace's board, and names no path of this machine
