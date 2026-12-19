## ADDED Requirements

### Requirement: A spec's tasks through its changes
For a spec, `factory links` SHALL list each task labelled with a change, active or archived, whose deltas touch the spec, under relation `task`, naming that change: `via <change>` in text and a `via` field in `--json`. A link found any other way SHALL have no `via`. The links SHALL be worked out on each read from the tasks' labels and the changes' deltas, and stored in no file.

#### Scenario: Tasks of two changes
- **WHEN** active change `add-imu` and archived change `old-one` both touch spec `motor`, TASK-1 is labelled `add-imu` and TASK-2 `old-one`
- **THEN** `factory links spec:motor` lists both changes, TASK-1 via `add-imu` and TASK-2 via `old-one`

#### Scenario: Task relabelled
- **WHEN** the label `add-imu` is taken off TASK-1 and a person runs `factory links spec:motor` again
- **THEN** TASK-1 is no longer listed
