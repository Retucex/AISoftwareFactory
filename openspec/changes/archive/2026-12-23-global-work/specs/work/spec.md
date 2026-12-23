## ADDED Requirements

### Requirement: Global task's context
For a global task, `factory work` SHALL say it is global and print the workspace's folder and the notices that apply everywhere.

#### Scenario: Global task
- **WHEN** a person runs `factory work` on a task labelled `global`, and one notice applies everywhere and one only in `shop`
- **THEN** the output says the task is global, and prints the workspace's folder and the first notice only
