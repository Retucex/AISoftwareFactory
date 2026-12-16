## ADDED Requirements

### Requirement: Stores validated
`factory index` SHALL run `openspec validate --all` in each store it reads and SHALL report each invalid spec or change with its store and first error. These SHALL be warnings, and failures under `--check`.

#### Scenario: Invalid spec
- **WHEN** a spec in `targets/app/openspec/` has a requirement with no scenario
- **THEN** index warns naming the store, the spec and the error

#### Scenario: Invalid change under check
- **WHEN** `factory index --check` runs and an active change does not validate
- **THEN** it reports the change and exits non-zero

### Requirement: Finished changes reported
Index SHALL report an active change that has at least one slice task and whose slice tasks are all Done, naming `factory tasks-md <change>` and `openspec archive <change>`. This SHALL be a warning and SHALL NOT fail index, even under `--check`.

#### Scenario: All slices done
- **WHEN** both tasks labelled `login` are Done and change `login` is active
- **THEN** index warns that `login` is ready to archive and names the two commands, and `--check` still passes

#### Scenario: Slice still open
- **WHEN** one task labelled `login` is In Progress
- **THEN** index says nothing about archiving `login`
