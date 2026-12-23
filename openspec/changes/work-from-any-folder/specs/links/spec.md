## ADDED Requirements

### Requirement: Links in a registered repo
In a registered repo, with no workspace folder at or above it and no `--workspace`, `factory links` SHALL act on the workspace that registers the repo and SHALL name its folder, against which the paths it prints resolve. `--json` SHALL keep its shape. In a repo no listed workspace registers it SHALL fail and name `factory register`.

#### Scenario: Repo at none
- **WHEN** a person runs `factory links WS-2` in the checkout of `shop`, at `none`, and WS-2 is a task on the workspace's board
- **THEN** links names the workspace's folder and lists the task's links

#### Scenario: Unregistered repo
- **WHEN** a person runs `factory links WS-2` in a repo no listed workspace registers
- **THEN** it exits non-zero and names `factory register`

### Requirement: Items a repo keeps itself
In a registered repo at `full` with no `--workspace`, links SHALL refuse a task or decision ID, say that it does not read the repo's own board, and name the `backlog` command that shows the item. In a repo at `specs` or `full`, when no change or spec has the name given, the message SHALL say that the repo's own `openspec/` is not read.

#### Scenario: Same ID on two boards
- **WHEN** `pilot`, at `full`, and the workspace both have a TASK-1, and a person runs `factory links TASK-1` in the checkout of `pilot`
- **THEN** links exits non-zero, does not show the workspace's TASK-1, and names `backlog task view TASK-1`

#### Scenario: Change in the repo
- **WHEN** change `paging` is in the `openspec/` of `api`, at `specs`, and a person runs `factory links paging` there
- **THEN** links exits non-zero and says that the repo's own `openspec/` is not read
