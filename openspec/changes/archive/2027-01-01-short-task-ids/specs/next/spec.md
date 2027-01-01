## MODIFIED Requirements

### Requirement: Registered repos covered
In a workspace, `factory next` SHALL cover the workspace's own board and the board of each registered repo: in `targets/<repo>/` at `none` and `specs`, and in the checkout recorded on this machine at `full`. Each task and change from a repo's own board or checkout SHALL be marked with the repo's name. A repo that is itself the workspace SHALL be covered once.

#### Scenario: Repo at full
- **WHEN** repo `shop` is registered at `full` and its board has a ready task `PF-3`
- **THEN** next in the workspace lists `PF-3`, marked `shop`

#### Scenario: Workspace registered as a repo
- **WHEN** a workspace has a repo doc for its own repo at `full`
- **THEN** each of its tasks is listed once

### Requirement: Next in a registered repo
In a registered repo, with no workspace folder at or above it and neither `--workspace` nor `--all`, next SHALL show that repo's work only: at `full`, its own board and changes; at `specs`, its board in the workspace and its own changes; at `none`, that board and the changes of its store in the workspace. At `none` and `specs` it SHALL also show the tasks on the workspace's board labelled with its name. It SHALL read the repo's files from the checkout it runs in.

#### Scenario: Repo at full
- **WHEN** a person runs `factory next` in the checkout of `shop`, registered at `full`
- **THEN** it lists `shop`'s tasks and changes, and none of the workspace's or another repo's

#### Scenario: Repo at none
- **WHEN** a person runs `factory next` in the checkout of `app`, registered at `none`
- **THEN** it lists the tasks of `targets/app/backlog/`, the workspace's tasks labelled `app` and the changes in `targets/app/`, and no others

#### Scenario: Another worktree
- **WHEN** a task is In Progress in the worktree next runs in, and To Do in the recorded checkout
- **THEN** next lists it as In Progress

### Requirement: Folder of each board
When next lists a task from a repo's own board, it SHALL end with one line per board with a listed task, giving the repo's name and the folder where `backlog task view <id>` finds its tasks.

#### Scenario: Two boards shown
- **WHEN** next in the workspace lists tasks from its own board and from `shop`'s
- **THEN** it ends with the workspace's folder and the folder that holds `shop`'s board
