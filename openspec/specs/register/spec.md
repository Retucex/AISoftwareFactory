# register Specification

## Purpose

Tell a workspace about a product repo: where it is, its footprint, and where its specs and tasks live (docs/conventions.md §2.3).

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
Register SHALL write, at footprint `none` (the default), only in the workspace: the store `targets/<name>/` listed in `factory.yml`, its `GLOSSARY.md`, the skills' config in `targets/<name>/agents/` and `knowledge/repos/<name>.md`, changing only `.git/info/exclude` in the repo. At `specs` it SHALL write the repo doc in the workspace and `openspec/`, `GLOSSARY.md` and `docs/agents/` in the repo; at `full` also the repo's `backlog/` and a tracker doc.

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
