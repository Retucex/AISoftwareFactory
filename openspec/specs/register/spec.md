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
The repo's name SHALL be its folder name in lowercase kebab-case unless `--name` gives another, and SHALL be used for its `repos/` doc, its `targets/` folder, its OpenSpec store id and its label. Register SHALL refuse the name `global`, which marks work that belongs to no repo.

#### Scenario: Mixed-case folder
- **WHEN** the folder is `TeensyPilot`
- **THEN** the repo is registered as `teensypilot`

#### Scenario: Reserved name
- **WHEN** the folder is `Global` and no `--name` is given
- **THEN** register writes nothing, says the name is reserved and names `--name`

### Requirement: Footprint decides where files go
At footprint `none` (the default) register SHALL write only in the workspace: the store `targets/<name>/` listed in `factory.yml`, its `GLOSSARY.md`, the skills' config in `targets/<name>/agents/` and `knowledge/repos/<name>.md`. In the repo it SHALL change only `.git/info/exclude` and the `.groma` symlink it lists.

At `specs` it SHALL write the repo doc in the workspace and `openspec/`, `GLOSSARY.md` and `docs/agents/` in the repo; at `full` also a tracker doc.

#### Scenario: Footprint none
- **WHEN** a person registers a repo with no `--footprint`
- **THEN** `git status` in the repo shows no change

### Requirement: Nothing overwritten
Register SHALL NOT overwrite an existing file, SHALL refuse a repo that a workspace on this machine has already registered, except to record its checkout again, and SHALL warn when the repo has no `origin` remote, since it is then recognised only where its checkout is recorded.

#### Scenario: Registered twice
- **WHEN** a person registers a repo that another workspace on this machine registered
- **THEN** register refuses and names that workspace

#### Scenario: No origin
- **WHEN** the repo has no `origin` remote
- **THEN** register still registers it and warns that moving the folder needs `factory register <path> --name <repo>`, and to set `resource:` in the repo doc once it has an `origin`

### Requirement: Fast-lane test in the tracker doc
The Backlog.md tracker doc that register writes SHALL tell the agent, where it fetches a ticket to build, to apply the fast-lane test before building, as the workspace instructions do.

#### Scenario: Implement fetches a ticket
- **WHEN** `/implement` reads the tracker doc to fetch a ticket that changes a requirement and has no change-name label
- **THEN** the doc tells it to ask with a `Q:` comment and `needs-info` instead of building

### Requirement: Map set up and scanned
When groma is installed and `--no-map` is not given, register SHALL set up the repo's map (`targets/<name>/groma/` at `none`, reached through the `.groma` symlink; `groma/` in the repo otherwise), add each scanner `groma scanner discover` recommends at exactly the version the lockfile's `scanners` section pins, and run a first `groma scan`, then set back any scanner the scan moved off the lockfile's version, and pass on each error a scanner reports.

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
The `domain.md` that register writes SHALL say where the repo's decisions are read and where new ones are recorded: at `full`, the Backlog.md board in the repo; at `none` and `specs`, the repo's board in the workspace. At `full` it SHALL name `backlog decision list --plain` and SHALL NOT mention `docs/adr/`.

#### Scenario: Footprint full
- **WHEN** a person registers a repo at `full`
- **THEN** its `docs/agents/domain.md` names `backlog decision list --plain` for reading decisions, sends new ones to the repo's board, and does not mention `docs/adr/`

#### Scenario: Footprint specs
- **WHEN** a person registers a repo at `specs`
- **THEN** its `docs/agents/domain.md` sends new decisions to the repo's board in `targets/<name>/` of the workspace, and names no path of this machine

### Requirement: Issue tracker chosen
`factory register --tracker <tool>` SHALL set which tool owns the status of the repo's work: `backlog` (the default) or any tool the toolkit has a tracker template for. For a tool other than `backlog` it SHALL write that tool's tracker doc, at `none` in `targets/<name>/agents/` and at `specs` in the repo's `docs/agents/`, and SHALL record the tool as `tracker:` in the repo doc. It SHALL refuse a tool it has no template for, naming those it has, and any tool but `backlog` at `full`.

#### Scenario: GitHub Issues at footprint none
- **WHEN** a person registers a repo with `--tracker github`
- **THEN** `targets/<name>/agents/issue-tracker.md` is the GitHub doc, the repo doc has `tracker: github`, and `git status` in the repo shows no change

#### Scenario: Unknown tool
- **WHEN** a person registers a repo with `--tracker trello`
- **THEN** register refuses, names the tools it knows, and writes nothing

#### Scenario: Footprint full
- **WHEN** a person registers a repo with `--tracker github --footprint full`
- **THEN** register refuses, since at `full` the repo's own board owns status

### Requirement: Tracker project
For a tool other than `backlog`, register SHALL record the project that holds the issues as `tracker_project:` in the repo doc, use it in the tracker doc's commands, and print it. It SHALL be the host and path of `origin`, or the value of `--tracker-project`, and register SHALL refuse a value that could not stand unquoted in a command.

#### Scenario: From origin
- **WHEN** `origin` is `git@github.com:acme/api.git` and a person registers with `--tracker github`
- **THEN** the repo doc has `tracker_project: github.com/acme/api` and the tracker doc's commands name it

#### Scenario: Fork
- **WHEN** a person registers a fork with `--tracker-project github.com/upstream/api`
- **THEN** the tracker doc's commands name `github.com/upstream/api`

#### Scenario: No origin
- **WHEN** the repo has no `origin` and no `--tracker-project` is given
- **THEN** register refuses and asks for `--tracker-project`

### Requirement: GitHub tracker doc
The GitHub tracker doc SHALL give the `gh` command to create, list, read, label, comment on and close an issue, SHALL have each task on the repo's board in the workspace link its issue as a reference and carry no triage label but `ready-for-agent` and `ready-for-human`, and SHALL have the pull request name its issue with a closing keyword, so that merging closes the issue.

#### Scenario: Issue picked up
- **WHEN** an agent starts work on an issue
- **THEN** the doc has it create a task on the repo's board in the workspace with the issue's URL in its references, or use the one that is there

#### Scenario: Work merged
- **WHEN** the pull request of a finished issue merges
- **THEN** the doc has the agent read the issue's state with `factory issue` before it closes the task, and close the issue by hand only when no pull request delivers it

### Requirement: Fast-lane test for a team's issue
The tracker doc of a tool other than `backlog` SHALL tell the agent, where it fetches a ticket to build, to apply the fast-lane test and to ask its question on the working copy, not on the team's issue.

#### Scenario: Issue that changes a requirement
- **WHEN** `/implement` fetches an issue that changes a requirement and whose task has no change-name label
- **THEN** the doc has it ask with a `Q:` comment on the task and take `ready-for-agent` off, and leave it unbuilt

### Requirement: Checkout recorded again
`factory register <path> --name <repo>`, for a repo already registered, SHALL record the path as its checkout on this machine and change nothing else, when the repo at the path has the registered `origin`, or when neither has one and no checkout exists where one was recorded. Otherwise it SHALL refuse and say why.

#### Scenario: Moved repo with no origin
- **WHEN** the folder of `notes`, with no `origin`, was moved and a person runs `factory register ~/new/notes --name notes`
- **THEN** the new path is recorded, the workspace's files are unchanged, and `factory next` works in the folder

#### Scenario: Another project
- **WHEN** `notes` is still where it was recorded and a person gives another repo with no `origin` the name `notes`
- **THEN** register refuses and names the recorded checkout

### Requirement: Folder of repos registered
`factory register --all <folder>` SHALL find the git repos below the folder, at any depth, that no listed workspace registers, leaving out workspaces, worktrees and repos inside another repo. In a terminal it SHALL show them as a checklist with none ticked and register those the person ticks, in one workspace, at `none`. Without a terminal it SHALL only list them, and with `--yes` register them all.

#### Scenario: Pick two of three
- **WHEN** a person ticks two of the three repos listed and confirms
- **THEN** those two are registered at `none` in the chosen workspace, and nothing is written for the third

#### Scenario: Agent session
- **WHEN** it runs without a terminal and without `--yes`
- **THEN** it lists the repos and registers none

#### Scenario: One fails
- **WHEN** two of the repos would get the same name
- **THEN** the second is named with the reason and `--name`, the rest are registered, and it exits non-zero

### Requirement: No map on request
With `--no-map`, register SHALL set up no map and SHALL write `map: none` in the repo doc. At `none` it SHALL then change nothing in the product repo, `.git/info/exclude` included.

#### Scenario: Untouched repo
- **WHEN** a person runs `factory register --no-map <repo>` at `none`
- **THEN** every file in the repo's folder, `.git` included, is as before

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
