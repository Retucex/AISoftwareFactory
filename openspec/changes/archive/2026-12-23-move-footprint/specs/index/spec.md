## MODIFIED Requirements

### Requirement: Labels and changes agree
Index SHALL read the board and each OpenSpec store (the workspace's own and each `targets/<repo>/`) through their JSON commands and report a task label that names no change, repo or known label (`global` is one), suggesting the nearest change name, and an archived change whose slice tasks are not all Done. These SHALL be warnings, and failures under `--check`. Tasks on the workspace's board of a repo at footprint `specs` or `full` SHALL be skipped.

#### Scenario: Typo in a change label
- **WHEN** a task is labelled `pilot2-flight-cor` and the change `pilot2-flight-core` exists
- **THEN** index warns that the label names no change and suggests `pilot2-flight-core`

#### Scenario: Archived too early
- **WHEN** a change is archived while a task labelled with it is To Do
- **THEN** index reports it, and `--check` exits non-zero

#### Scenario: Finished before the repo got its own board
- **WHEN** a finished task on the workspace's board is labelled `pilot` and `add-imu`, and `pilot` moved to `full` with its change `add-imu`
- **THEN** index says nothing about the label

### Requirement: Decisions and changes name each other
Index SHALL report a decision on a change's `Decisions:` line whose Related list does not name `change:<name>`, a decision whose Related list names `change:<name>` when that change's `Decisions:` line does not name it, and a decision on a `Decisions:` line that does not exist; an archived decision exists. For an archived change of a repo whose board moved to the workspace, a number on that line SHALL mean the decision it was recreated as. These SHALL be warnings, and failures under `--check`.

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
- **WHEN** `pilot`'s archived change `old` has `Decisions: decision-1`, and `factory footprint pilot none` recreated that decision as decision-7, whose Related list names `change:old`
- **THEN** index reports nothing for `old`

### Requirement: Related entries resolve
Index SHALL report a bullet in a decision's Related list whose item has the form of a task ID, a decision ID, `change:<name>`, `spec:<id>` or a `knowledge/` path and names nothing in the workspace. Other entries (free text, URLs, repo names, `groma:` references) SHALL NOT be checked, and neither SHALL a `change:` or `spec:` entry of a decision of a repo at footprint `specs`, whose store the workspace does not read. These SHALL be warnings, and failures under `--check`.

#### Scenario: Typo in a change name
- **WHEN** decision-14's Related list has `change:refrenced-stores` and no such change exists in any store
- **THEN** index warns naming the decision and the entry

#### Scenario: Archived decision
- **WHEN** a Related list has decision-2, which is in the archive of the board
- **THEN** index says nothing about it

#### Scenario: Free text
- **WHEN** a Related bullet is `- the 2026 design review`
- **THEN** index says nothing about it
