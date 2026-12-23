## ADDED Requirements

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

## MODIFIED Requirements

### Requirement: Footprint decides where files go
At footprint `none` (the default) register SHALL write only in the workspace: the store `targets/<name>/` listed in `factory.yml`, its `GLOSSARY.md`, the skills' config in `targets/<name>/agents/` and `knowledge/repos/<name>.md`. In the repo it SHALL change only `.git/info/exclude` and the `.groma` symlink it lists.

At `specs` it SHALL write the repo doc in the workspace and `openspec/`, `GLOSSARY.md` and `docs/agents/` in the repo; at `full` also `backlog/` and a tracker doc.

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
