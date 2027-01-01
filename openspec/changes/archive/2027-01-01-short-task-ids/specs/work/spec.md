## MODIFIED Requirements

### Requirement: Task found on any board
`factory work` SHALL look for the task on the current workspace's board and those of its repos, then, when none has it, in the other listed workspaces. When several tasks match it SHALL list them, exit non-zero and ask for `--repo` or `--workspace`, which limit the search. When none matches it SHALL exit non-zero.

#### Scenario: Another workspace
- **WHEN** the current workspace has no task `TF-3` and another listed one has
- **THEN** its context is printed, naming that workspace

#### Scenario: Same ID twice
- **WHEN** `TASK-1` is on the boards of two repos at `full` and a person runs `factory work TASK-1`
- **THEN** both are listed with their repos, no context is printed, and it exits non-zero

#### Scenario: Repo given
- **WHEN** the person adds `--repo pilot`
- **THEN** the context of `pilot`'s TASK-1 is printed

### Requirement: A task's context
`factory work <task>` SHALL print, in any folder, the task's ID and title, its repo with its footprint, repo doc and checkout, where that repo's specs, glossary and skills' config are, and the folder to run `backlog` in. At footprint `none` it SHALL also print the rule that no factory file is written in the repo.

#### Scenario: From another repo
- **WHEN** a session in `shop` runs `factory work API-2`, a task on the board of `api`, which is at `none`
- **THEN** it prints `api`'s checkout, `targets/api/` as the place of its specs, glossary and skills' config, `targets/api/` as the folder for `backlog`, and the footprint rule

#### Scenario: Repo at full
- **WHEN** the task is on the board of `pilot`, at `full`
- **THEN** the specs, glossary, skills' config and `backlog` folder it prints are in `pilot`'s checkout

#### Scenario: No checkout
- **WHEN** `api` has no checkout recorded on this machine
- **THEN** it says so, names the command that records one, and prints the rest
