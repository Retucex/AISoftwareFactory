## ADDED Requirements

### Requirement: A spec's tasks in its links
In `factory view`, a spec's links SHALL include the tasks `factory links` lists for it, each line naming the change it came through.

#### Scenario: Spec selected
- **WHEN** a person selects spec `motor`, and TASK-1 is labelled with a change that touches it, `add-imu`
- **THEN** the links pane lists TASK-1 with `via add-imu`, and following the link selects TASK-1
