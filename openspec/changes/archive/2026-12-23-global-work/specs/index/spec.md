## ADDED Requirements

### Requirement: Unassigned tasks reported
On the board of a workspace with at least one registered repo, index SHALL warn about each task that is not Done and is unassigned (`item-ownership`), and about each that has both `global` and a repo's label, naming the labels to add or remove. Neither SHALL fail `--check`.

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

## MODIFIED Requirements

### Requirement: Labels and changes agree
Index SHALL read the board and each OpenSpec store (the workspace's own and each `targets/<repo>/`) through their JSON commands and report a task label that names no change, repo or known label (`global` is one), suggesting the nearest change name, and an archived change whose slice tasks are not all Done. These SHALL be warnings, and failures under `--check`. Tasks of a repo at footprint `specs` SHALL be skipped.

#### Scenario: Typo in a change label
- **WHEN** a task is labelled `pilot2-flight-cor` and the change `pilot2-flight-core` exists
- **THEN** index warns that the label names no change and suggests `pilot2-flight-core`

#### Scenario: Archived too early
- **WHEN** a change is archived while a task labelled with it is To Do
- **THEN** index reports it, and `--check` exits non-zero
