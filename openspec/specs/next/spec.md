# next Specification

## Purpose

Say what to work on at the start of a session, from the board and the active changes' folder names (docs/workflow.md §1).

Code: `groma:nextcommand`, `groma:board`.

## Requirements

### Requirement: In-progress work first
`factory next` SHALL list the tasks In Progress first, each with its latest note and what still blocks it, then the To Do tasks whose dependencies are all Done, by priority. Where it covers several boards, each of the two SHALL be one list across them, and dependencies SHALL be looked up on the task's own board.

#### Scenario: Resume
- **WHEN** one task is In Progress with a note
- **THEN** next lists it first with that note

#### Scenario: Two boards
- **WHEN** the workspace's board has a ready task of medium priority, and the board of repo `shop` at `full` has a ready task of high priority and one In Progress
- **THEN** next lists `shop`'s task In Progress first, and `shop`'s ready task before the workspace's

#### Scenario: Same ID on two boards
- **WHEN** a task on `shop`'s board depends on its own TASK-1, which is To Do, and the workspace's TASK-1 is Done
- **THEN** next does not list that task as ready

### Requirement: Filters
`--label` SHALL limit the list to tasks with that label and `--limit` SHALL cap the ready tasks shown, in total over every board. A label that is a registered repo's name SHALL also select every task on that repo's own board.

#### Scenario: Label filter
- **WHEN** a person runs `factory next --label cli`
- **THEN** only tasks labelled `cli` are listed

#### Scenario: Repo at full as the label
- **WHEN** repo `shop` is at `full`, no task on its board has the label `shop`, and a person runs `factory next --label shop` in the workspace
- **THEN** the tasks of `shop`'s board are listed, with any task on the workspace's board labelled `shop`

#### Scenario: One limit
- **WHEN** two boards have four ready tasks each and a person runs `factory next --limit 5`
- **THEN** five ready tasks are listed

### Requirement: Research warnings counted
In the workspace, next SHALL give a count of research status warnings when there are any. For a single repo it SHALL leave the count out.

#### Scenario: Stale research
- **WHEN** three research notes have status warnings
- **THEN** next gives `Research notes: 3 status warning(s); factory index lists them.`

#### Scenario: In a product repo
- **WHEN** three research notes have status warnings and next runs in a registered repo
- **THEN** it does not mention them

### Requirement: Changes ready to archive
Next SHALL list each active change that has at least one slice task and whose slice tasks are all Done, using the same rule as index's finished-change report, and SHALL name `openspec archive <change>`. It SHALL cover the workspace's stores and the checkouts of registered repos at `specs` and `full`, matching a change to the board that holds its slices.

#### Scenario: All slices done
- **WHEN** both tasks labelled `login` are Done and change `login` is active
- **THEN** next lists `login` as ready to archive

#### Scenario: Slice open
- **WHEN** one task labelled `login` is In Progress
- **THEN** next does not list `login` as ready to archive

#### Scenario: Repo at specs
- **WHEN** change `cart` is active in the checkout of repo `shop` at `specs`, and its slices on the workspace's board are all Done
- **THEN** next lists `cart`, marked `shop`, as ready to archive

### Requirement: Changes with no slices
Next SHALL list each active change that no task is labelled with, in the workspace's stores and in the checkouts of registered repos at `specs` and `full`.

#### Scenario: Just promoted
- **WHEN** change `search` is active and no task carries the label `search`
- **THEN** next lists `search` as having no slices yet

#### Scenario: Promoted in a repo at full
- **WHEN** change `search` is active in the checkout of repo `shop` at `full`, and no task on `shop`'s board carries the label `search`
- **THEN** next lists `search`, marked `shop`, as having no slices yet

### Requirement: Label filter on changes
With `--label`, next SHALL list only the changes the label names, those with a slice task carrying the label, and those of the repo the label names, whether in its store in the workspace or in its checkout.

#### Scenario: Repo label
- **WHEN** change `cart` in `targets/shop/` has no slices and a person runs `factory next --label shop`
- **THEN** next lists `cart` as having no slices yet, and no change of another repo

#### Scenario: Repo label at full
- **WHEN** change `cart` in the checkout of repo `shop` at `full` has no slices and a person runs `factory next --label shop`
- **THEN** next lists `cart` as having no slices yet, and no change of another repo

### Requirement: Registered repos covered
In a workspace, `factory next` SHALL cover the workspace's own board and the board of each registered repo: in `targets/<repo>/` at `none` and `specs`, and in the checkout recorded on this machine at `full`. Each task and change from a repo's own board or checkout SHALL be marked with the repo's name. A repo that is itself the workspace SHALL be covered once.

#### Scenario: Repo at full
- **WHEN** repo `shop` is registered at `full` and its board has a ready task `PF-3`
- **THEN** next in the workspace lists `PF-3`, marked `shop`

#### Scenario: Workspace registered as a repo
- **WHEN** a workspace has a repo doc for its own repo at `full`
- **THEN** each of its tasks is listed once

### Requirement: Ready counts per repo
When next covers several boards and the limit hides ready tasks, it SHALL give the number of ready tasks of each repo that has some, and of the workspace.

#### Scenario: Repo below the limit
- **WHEN** the five ready tasks shown are all the workspace's, and `shop` has two more
- **THEN** next says `shop` has 2 ready

### Requirement: Folder of each board
When next lists a task from a repo's own board, it SHALL end with one line per board with a listed task, giving the repo's name and the folder where `backlog task view <id>` finds its tasks.

#### Scenario: Two boards shown
- **WHEN** next in the workspace lists tasks from its own board and from `shop`'s
- **THEN** it ends with the workspace's folder and the folder that holds `shop`'s board

### Requirement: Skipped repos named
In a workspace, next SHALL name each registered repo at `specs` or `full` that has no checkout recorded on this machine, with the `factory map <path>` command that records one, and each repo whose board or changes cannot be read. It SHALL still list the rest and exit 0.

#### Scenario: No checkout
- **WHEN** `shop` at `full` has no checkout recorded and the workspace has a ready task
- **THEN** next lists that task, says `shop` was skipped and names `factory map`, and exits 0

#### Scenario: Unreadable board
- **WHEN** the board in `shop`'s checkout cannot be read
- **THEN** next names `shop`, lists the other boards' tasks and exits 0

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

### Requirement: Next in an unregistered repo
In a git repo that is no workspace and that no listed workspace registers, next SHALL list nothing, exit non-zero and name `factory register`.

#### Scenario: Unregistered repo
- **WHEN** a person runs `factory next` in a clone no workspace registers
- **THEN** it exits non-zero, names `factory register`, and does not show the default workspace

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

### Requirement: Ready global tasks counted
In a registered repo, the line that counts ready tasks in other repos SHALL also give the number of ready global tasks, when there are any, and SHALL be printed when only those exist.

#### Scenario: Only global work
- **WHEN** a person runs `factory next` in `shop`, no other repo has a ready task, and one task labelled `global` is ready
- **THEN** next ends by saying 1 global task is ready and names `--all`
