## ADDED Requirements

### Requirement: Decisions line read
For each active and archived change in each store it reads, `factory index` SHALL take the decisions a change builds from the `Decisions:` line that opens the What Changes section of its `proposal.md`. A decision mentioned elsewhere in the proposal SHALL NOT be taken as built by it, and a proposal with no `Decisions:` line SHALL NOT be reported.

#### Scenario: Background mention
- **WHEN** a proposal mentions decision-8 in its Impact section and its `Decisions:` line does not name it
- **THEN** index says nothing about decision-8

### Requirement: Decisions and changes name each other
Index SHALL report a decision on a change's `Decisions:` line whose Related list does not name `change:<name>`, a decision whose Related list names `change:<name>` when that change's `Decisions:` line does not name it, and a decision on a `Decisions:` line that does not exist. These SHALL be warnings, and failures under `--check`.

#### Scenario: Decision side missing
- **WHEN** change `referenced-stores` has `Decisions: decision-14` and decision-14's Related list does not name `change:referenced-stores`
- **THEN** index warns naming the decision and the change, and `--check` exits non-zero

#### Scenario: Proposal side missing
- **WHEN** decision-14's Related list names `change:referenced-stores` and that proposal's `Decisions:` line is `none`
- **THEN** index warns naming the decision and the change

#### Scenario: No such decision
- **WHEN** a `Decisions:` line names decision-99 and no decision-99 exists
- **THEN** index warns that the change names a decision that does not exist

### Requirement: Related entries resolve
Index SHALL report a bullet in a decision's Related list whose item has the form of a task ID, a decision ID, `change:<name>`, `spec:<id>` or a `knowledge/` path and names nothing in the workspace. Other entries (free text, URLs, repo names, `groma:` references) SHALL NOT be checked. These SHALL be warnings, and failures under `--check`.

#### Scenario: Typo in a change name
- **WHEN** decision-14's Related list has `change:refrenced-stores` and no such change exists in any store
- **THEN** index warns naming the decision and the entry

#### Scenario: Free text
- **WHEN** a Related bullet is `- the 2026 design review`
- **THEN** index says nothing about it
