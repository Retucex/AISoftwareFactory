# relink Specification

## Purpose

Keep tasks' documentation links working after `openspec archive` moves a change's folder (docs/workflow.md §2).

Code: `groma:relinkcommand`, `groma:taskdocs`.

## Requirements

### Requirement: Documentation follows the archive
`factory relink <change>` SHALL replace, on each task of the board, every documentation path inside `openspec/changes/<change>/` with the same file in the change's archive folder, keeping the task's other documentation. It SHALL write through `backlog task edit`, name each task it changed, and change nothing when no path is stale.

#### Scenario: Slices of an archived change
- **WHEN** change `add-imu` was archived as `2026-12-19-add-imu`, and TASK-1 documents `openspec/changes/add-imu/specs/imu/spec.md` and `docs/imu.md`
- **THEN** relink points TASK-1 at `openspec/changes/archive/2026-12-19-add-imu/specs/imu/spec.md`, and `docs/imu.md` stays

#### Scenario: Run again
- **WHEN** relink runs a second time
- **THEN** it says no link is stale and exits zero

### Requirement: Only an archived change
Relink SHALL refuse a change that is still active or that no store holds, changing nothing.

#### Scenario: Not archived yet
- **WHEN** `openspec/changes/add-imu/` still exists
- **THEN** relink refuses and names `openspec archive add-imu`

### Requirement: Board and store found
Relink SHALL find the board and the change's store as `factory tasks-md` does, and SHALL ask for `--repo <name>` when two stores have archived a change of that name.

#### Scenario: Repo at footprint full
- **WHEN** relink runs in a registered repo at `full`
- **THEN** it changes the tasks of the repo's own board

### Requirement: Named in the release commands
Where index, next and the work view name the commands that release a change, they SHALL end with `factory relink <change>`.

#### Scenario: Change ready to archive
- **WHEN** every slice of change `login` is Done and index runs
- **THEN** its warning names `factory tasks-md login`, `openspec archive login` and `factory relink login`, in that order
