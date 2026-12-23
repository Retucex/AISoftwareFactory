# work Specification

## Purpose

Give the context a task needs from any folder: its repo, its checkout, where its files are and the notices in force (docs/user-guide.md §4).

Code: `groma:workcommand`.

## Requirements

### Requirement: A task's context
`factory work <task>` SHALL print, in any folder, the task's ID and title, its repo with its footprint, repo doc and checkout, where that repo's specs, glossary and skills' config are, and the folder to run `backlog` in. At footprint `none` it SHALL also print the rule that no factory file is written in the repo.

#### Scenario: From another repo
- **WHEN** a session in `shop` runs `factory work WS-2`, a task labelled `api`, which is at `none`
- **THEN** it prints `api`'s checkout, `targets/api/` as the place of its specs, glossary and skills' config, the workspace as the folder for `backlog`, and the footprint rule

#### Scenario: Repo at full
- **WHEN** the task is on the board of `pilot`, at `full`
- **THEN** the specs, glossary, skills' config and `backlog` folder it prints are in `pilot`'s checkout

#### Scenario: No checkout
- **WHEN** `api` has no checkout recorded on this machine
- **THEN** it says so, names the command that records one, and prints the rest

### Requirement: Several repos or none
For a task labelled with several registered repos, `factory work` SHALL give the context of each. For a task that names none, it SHALL say so and give the workspace.

#### Scenario: Two repos
- **WHEN** a task is labelled `api` and `shop`
- **THEN** both checkouts are printed, each with where its files are

#### Scenario: No repo
- **WHEN** a task on the workspace's board has no repo label
- **THEN** it says the task names no repo and prints the workspace's folder

### Requirement: Notices for the task
`factory work` SHALL print in full the active notices that apply to the task's repos, as `factory notices` does in those repos, each once. For a task that names no repo these SHALL be the notices that apply everywhere.

#### Scenario: Notice for the other repo
- **WHEN** a session started in `shop` runs `factory work` on a task of `api`, and an active notice has `repos: [api]`
- **THEN** that notice is printed, and one with `repos: [shop]` is not

### Requirement: Instructions named, not printed
`factory work` SHALL give the path of the workspace's `CLAUDE.md`, when it has one, and say to read it before working if it is not loaded. It SHALL NOT print its text.

#### Scenario: Session from the home folder
- **WHEN** a session that got only the pointer runs `factory work WS-1`
- **THEN** the output tells it to read the workspace's `CLAUDE.md` and gives the path

### Requirement: Task found on any board
`factory work` SHALL look for the task on the current workspace's board and those of its repos at `full`, then, when none has it, in the other listed workspaces. When several tasks match it SHALL list them, exit non-zero and ask for `--repo` or `--workspace`, which limit the search. When none matches it SHALL exit non-zero.

#### Scenario: Another workspace
- **WHEN** the current workspace has no task `TF-3` and another listed one has
- **THEN** its context is printed, naming that workspace

#### Scenario: Same ID twice
- **WHEN** `TASK-1` is on the boards of two repos at `full` and a person runs `factory work TASK-1`
- **THEN** both are listed with their repos, no context is printed, and it exits non-zero

#### Scenario: Repo given
- **WHEN** the person adds `--repo pilot`
- **THEN** the context of `pilot`'s TASK-1 is printed

### Requirement: Work only reads
`factory work` SHALL change nothing: no task, no doc and no file in a repo.

#### Scenario: Task to do
- **WHEN** a person runs `factory work` on a task that is To Do
- **THEN** the task is still To Do

### Requirement: Agents told to run it
The workspace `CLAUDE.md` that `factory init` writes and the `factory` skill SHALL tell an agent to run `factory work <task>` before working on a task, also when it moves to another repo's task in the same session.

#### Scenario: New workspace
- **WHEN** a person creates a workspace
- **THEN** its `CLAUDE.md` holds the rule

### Requirement: Global task's context
For a global task, `factory work` SHALL say it is global and print the workspace's folder and the notices that apply everywhere.

#### Scenario: Global task
- **WHEN** a person runs `factory work` on a task labelled `global`, and one notice applies everywhere and one only in `shop`
- **THEN** the output says the task is global, and prints the workspace's folder and the first notice only
