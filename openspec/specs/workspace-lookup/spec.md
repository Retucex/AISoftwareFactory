# workspace-lookup Specification

## Purpose

Say which workspace a command or session uses in a folder that is in no git repo and no workspace, so work can start from any folder (decision-23).

Code: `groma:workspace`, `groma:repos`, `groma:machine`.

## Requirements

### Requirement: Folder that holds registered repos
A folder outside any git repo and any workspace SHALL resolve to a workspace that registers a repo whose recorded checkout is below it, at any depth: the default workspace when it registers one of them, else the first listed that does. Only checkouts that exist, of workspaces listed on the machine, SHALL count.

#### Scenario: Folder of repos
- **WHEN** the default workspace registers no repo below `~/work`, and the second listed one registers `~/work/acme/shop`
- **THEN** `~/work` and `~/work/acme` resolve to the second workspace

#### Scenario: Repos of two workspaces
- **WHEN** both listed workspaces register repos below `~/src`
- **THEN** `~/src` resolves to the default workspace

#### Scenario: Checkout gone
- **WHEN** the only checkout recorded below `~/old` has been deleted
- **THEN** `~/old` counts as holding no registered repo

### Requirement: Any other folder
The home folder and every folder above it SHALL count as holding no registered repo. A folder outside any git repo and any workspace that holds none SHALL resolve to the default workspace.

#### Scenario: Home folder
- **WHEN** registered checkouts are in `~/src`
- **THEN** `~` counts as holding none and resolves to the default workspace

### Requirement: Commands use it and name it
In such a folder, with no `--workspace`, `factory next`, `notices`, `links`, `index` and `view` SHALL act on the workspace the folder resolves to, writes included, as if run in it, and SHALL name its folder. Output for a program, such as `--json`, SHALL keep its shape. With no workspace listed they SHALL fail and name `factory init`.

#### Scenario: Notice added
- **WHEN** a person runs `factory notices add` in `~/src`, which resolves to workspace `~/src/mine`
- **THEN** the notice is written in `~/src/mine/knowledge/notices/` and the output names that folder

#### Scenario: Links as JSON
- **WHEN** an agent runs `factory links TASK-1 --json` in `~/src`
- **THEN** standard output is the JSON alone

#### Scenario: No workspace
- **WHEN** no workspace is listed and a person runs `factory index` in their home folder
- **THEN** it exits non-zero and names `factory init`
