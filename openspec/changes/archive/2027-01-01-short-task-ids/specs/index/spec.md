## MODIFIED Requirements

### Requirement: Decisions and changes name each other
Index SHALL report a decision on a change's `Decisions:` line whose Related list does not name `change:<name>`, a decision whose Related list names `change:<name>` when that change's `Decisions:` line does not name it, and a decision on a `Decisions:` line that does not exist; an archived decision exists. These SHALL be warnings, and failures under `--check`.

#### Scenario: Decision side missing
- **WHEN** change `referenced-stores` has `Decisions: decision-14` and decision-14's Related list does not name `change:referenced-stores`
- **THEN** index warns naming the decision and the change, and `--check` exits non-zero

#### Scenario: Proposal side missing
- **WHEN** decision-14's Related list names `change:referenced-stores` and that proposal's `Decisions:` line is `none`
- **THEN** index warns naming the decision and the change

#### Scenario: No such decision
- **WHEN** a `Decisions:` line names decision-99 and no decision-99 exists
- **THEN** index warns that the change names a decision that does not exist

#### Scenario: Archived before the board moved
- **WHEN** `pilot`'s archived change `old` has `Decisions: decision-1`, and `.factory/renumbered` says that decision became decision-7, whose Related list names `change:old`
- **THEN** index reports nothing for `old`

### Requirement: Labels and changes agree
Index SHALL read the workspace's board, each board in `targets/<repo>/` and each OpenSpec store (the workspace's own and each `targets/<repo>/`) through their JSON commands and report a task label that names no change, repo or known label (`global` is one), suggesting the nearest change name, and an archived change whose slice tasks are not all Done. These SHALL be warnings, and failures under `--check`. Tasks on the workspace's board of a repo at footprint `specs` or `full` SHALL be skipped.

#### Scenario: Typo in a change label
- **WHEN** a task is labelled `pilot2-flight-cor` and the change `pilot2-flight-core` exists
- **THEN** index warns that the label names no change and suggests `pilot2-flight-core`

#### Scenario: Archived too early
- **WHEN** a change is archived while a task labelled with it is To Do
- **THEN** index reports it, and `--check` exits non-zero

#### Scenario: Finished before the repo got its own board
- **WHEN** a finished task on the workspace's board is labelled `pilot` and `add-imu`, and `pilot` moved to `full` with its change `add-imu`
- **THEN** index says nothing about the label

### Requirement: Unassigned tasks reported
On the board of a workspace with at least one registered repo, index SHALL warn about each task that is not Done and is unassigned (`item-ownership`), and about each that has both `global` and a repo's label, naming the labels to add or remove. It SHALL also warn about an open task there whose only repo label is that of a repo with a board in `targets/<repo>/`, naming that folder. None of these SHALL fail `--check`.

#### Scenario: Task on the wrong board
- **WHEN** an open task on the workspace's board has the repo label `api` only, and `targets/api/backlog/` exists
- **THEN** index warns that the task belongs on `api`'s board and names `targets/api/`

#### Scenario: Label forgotten
- **WHEN** a workspace has registered `api` and an open task has the label `ready-for-agent` only
- **THEN** index warns that the task names no repo and is not `global`, and `--check` passes

#### Scenario: No registered repo
- **WHEN** a workspace registers no repo
- **THEN** index reports no unassigned task

#### Scenario: Repo at full
- **WHEN** a task on the board of a repo at `full` has no repo label
- **THEN** index does not report it

#### Scenario: Both labels
- **WHEN** an open task is labelled `global` and `api`
- **THEN** index warns that the two do not combine

## ADDED Requirements

### Requirement: Decision numbers across boards
A number on the line of a repo's change SHALL mean the decision on that repo's board, or the workspace's when that board has none. Where `.factory/renumbered` records that an earlier version recreated the decision, a number in an archived change SHALL mean the decision it became.

#### Scenario: Same number on two boards
- **WHEN** the workspace and `pilot` each have a decision-1, and `pilot`'s change `add-imu` has `Decisions: decision-1`
- **THEN** index compares that change with `pilot`'s decision-1 only
