## ADDED Requirements

### Requirement: Work in other repos counted
In a registered repo, next SHALL end with one line giving the number of ready tasks in the workspace's other registered repos and naming `--all`, when there are any. `--all` SHALL list what next lists in the workspace.

#### Scenario: Ready elsewhere
- **WHEN** a person runs `factory next` in `shop`, and `api` has two ready tasks
- **THEN** next lists `shop`'s work only and ends by saying 2 tasks are ready in other repos

#### Scenario: Everything
- **WHEN** the person runs `factory next --all` there
- **THEN** next lists the work of the whole workspace

#### Scenario: Nothing elsewhere
- **WHEN** no other repo has a ready task
- **THEN** the line is left out

## MODIFIED Requirements

### Requirement: Next in a registered repo
In a registered repo, with no workspace folder at or above it and neither `--workspace` nor `--all`, next SHALL show that repo's work only: at `full`, its own board and changes; at `specs`, the workspace's tasks labelled with its name and its own changes; at `none`, those tasks and the changes of its store in the workspace. It SHALL read the repo's files from the checkout it runs in.

#### Scenario: Repo at full
- **WHEN** a person runs `factory next` in the checkout of `shop`, registered at `full`
- **THEN** it lists `shop`'s tasks and changes, and none of the workspace's or another repo's

#### Scenario: Repo at none
- **WHEN** a person runs `factory next` in the checkout of `app`, registered at `none`
- **THEN** it lists the workspace's tasks labelled `app` and the changes in `targets/app/`, and no others

#### Scenario: Another worktree
- **WHEN** a task is In Progress in the worktree next runs in, and To Do in the recorded checkout
- **THEN** next lists it as In Progress

### Requirement: Next outside any repo
Outside a workspace and outside a git repo, with no `--workspace`, next SHALL show the workspace the folder resolves to (`workspace-lookup`) and say which one it used. With no workspace listed on the machine it SHALL fail and name `factory init`.

#### Scenario: Home folder
- **WHEN** a person runs `factory next` in their home folder, which is no git repo, and two workspaces are listed
- **THEN** next names the first one's folder and lists its work

#### Scenario: No workspace
- **WHEN** no workspace is listed on the machine
- **THEN** next exits non-zero and names `factory init`

#### Scenario: Folder of another workspace's repos
- **WHEN** a person runs `factory next` in a folder outside any repo that holds only repos of the second listed workspace
- **THEN** next names that workspace's folder and lists its work
