## ADDED Requirements

### Requirement: Tasks with no acceptance criteria reported
Index SHALL warn about each task that is not Done and has no acceptance criteria, naming the task and `backlog task edit <id> --ac`. These SHALL be warnings only, even with `--check`. Tasks labelled `map`, `research`, `prototype`, `grilling`, `task` or `needs-triage` SHALL be skipped.

#### Scenario: Open task with no criteria
- **WHEN** TASK-7 is To Do and has no acceptance criteria
- **THEN** index warns naming TASK-7 and the command that adds one, and `--check` still passes

#### Scenario: Done task
- **WHEN** a Done task has no acceptance criteria
- **THEN** index says nothing about it

#### Scenario: Decision task under a map
- **WHEN** an open task labelled `grilling` has no acceptance criteria
- **THEN** index says nothing about it
