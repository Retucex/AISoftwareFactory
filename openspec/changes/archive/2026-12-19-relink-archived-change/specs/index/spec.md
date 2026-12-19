## ADDED Requirements

### Requirement: Missing task documentation reported
Index SHALL warn about each documentation path of a task on the board that names no file or folder, looking in the workspace and, for a task labelled with a repo, in that repo's `targets/` folder and checkout. When the path is inside a change that was archived, it SHALL name `factory relink <change>`. These SHALL be warnings only, even with `--check`. URLs SHALL NOT be checked, nor a task whose repo has no checkout on this machine.

#### Scenario: Change archived
- **WHEN** TASK-1 documents `openspec/changes/add-imu/proposal.md` and `add-imu` was archived
- **THEN** index warns naming TASK-1, the path and `factory relink add-imu`, and `--check` still passes

#### Scenario: File gone
- **WHEN** TASK-2 documents `docs/old.md` and no such file exists
- **THEN** index warns naming TASK-2 and the path

#### Scenario: Repo not on this machine
- **WHEN** TASK-3 is labelled `pilot`, documents `docs/pinout.md`, and this machine has no checkout of `pilot`
- **THEN** index says nothing about it
