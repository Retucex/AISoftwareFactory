## ADDED Requirements

### Requirement: Notices checked
Index SHALL fail on a notice whose `until:` names no task on the board or no change in the workspace's stores. It SHALL warn, without failing even under `--check`, on a notice body over 300 characters, on more than 10 effectively active notices, and on each inactive notice, naming it as safe to delete. Index SHALL NOT delete a notice.

#### Scenario: Typo in until
- **WHEN** a notice has `until: TASK-4l`
- **THEN** index names the notice and the missing task and exits non-zero

#### Scenario: Ended notice
- **WHEN** a notice's `until:` task is Done
- **THEN** index warns that the notice is inactive and safe to delete, and `--check` still passes

## MODIFIED Requirements

### Requirement: Uncited knowledge docs
Review SHALL list a knowledge doc that no task, decision, change proposal or other knowledge doc cites by path. Notices SHALL NOT be listed: nothing is meant to cite them.

#### Scenario: Orphaned research
- **WHEN** `knowledge/research/old-note.md` is cited nowhere
- **THEN** review lists it

#### Scenario: Notice cited nowhere
- **WHEN** `knowledge/notices/linux-only.md` is cited nowhere
- **THEN** review does not list it
