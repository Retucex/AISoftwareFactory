## ADDED Requirements

### Requirement: Board of the repo
Register SHALL make the repo's Backlog.md board with the repo's short (`task-ids`) as its prefix: in `targets/<name>/backlog/` at `none` and `specs`, in the repo's `backlog/` at `full`. It SHALL print the short, and `--prefix` SHALL set another. It SHALL keep a board that is already there.

#### Scenario: Footprint none
- **WHEN** a person registers `TeensyPilot` with no options
- **THEN** `targets/teensypilot/backlog/` exists, register prints `TP`, and the first task made there is `TP-1`

#### Scenario: Short given
- **WHEN** a person registers it with `--prefix TEENS`
- **THEN** the first task is `TEENS-1`

#### Scenario: Registered with no board
- **WHEN** `api` is registered, has no board, and a person runs `factory register <path> --prefix API`
- **THEN** register makes the board and changes nothing else

## MODIFIED Requirements

### Requirement: Footprint decides where files go
At footprint `none` (the default) register SHALL write only in the workspace: the store `targets/<name>/` listed in `factory.yml`, its `GLOSSARY.md`, the skills' config in `targets/<name>/agents/` and `knowledge/repos/<name>.md`. In the repo it SHALL change only `.git/info/exclude` and the `.groma` symlink it lists.

At `specs` it SHALL write the repo doc in the workspace and `openspec/`, `GLOSSARY.md` and `docs/agents/` in the repo; at `full` also a tracker doc.

#### Scenario: Footprint none
- **WHEN** a person registers a repo with no `--footprint`
- **THEN** `git status` in the repo shows no change

### Requirement: Decisions in the domain doc
The `domain.md` that register writes SHALL say where the repo's decisions are read and where new ones are recorded: at `full`, the Backlog.md board in the repo; at `none` and `specs`, the repo's board in the workspace. At `full` it SHALL name `backlog decision list --plain` and SHALL NOT mention `docs/adr/`.

#### Scenario: Footprint full
- **WHEN** a person registers a repo at `full`
- **THEN** its `docs/agents/domain.md` names `backlog decision list --plain` for reading decisions, sends new ones to the repo's board, and does not mention `docs/adr/`

#### Scenario: Footprint specs
- **WHEN** a person registers a repo at `specs`
- **THEN** its `docs/agents/domain.md` sends new decisions to the repo's board in `targets/<name>/` of the workspace, and names no path of this machine

### Requirement: GitHub tracker doc
The GitHub tracker doc SHALL give the `gh` command to create, list, read, label, comment on and close an issue, SHALL have each task on the repo's board in the workspace link its issue as a reference and carry no triage label but `ready-for-agent` and `ready-for-human`, and SHALL have the pull request name its issue with a closing keyword, so that merging closes the issue.

#### Scenario: Issue picked up
- **WHEN** an agent starts work on an issue
- **THEN** the doc has it create a task on the repo's board in the workspace with the issue's URL in its references, or use the one that is there

#### Scenario: Work merged
- **WHEN** the pull request of a finished issue merges
- **THEN** the doc has the agent read the issue's state with `factory issue` before it closes the task, and close the issue by hand only when no pull request delivers it
