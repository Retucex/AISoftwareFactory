## ADDED Requirements

### Requirement: Ready global tasks counted
In a registered repo, the line that counts ready tasks in other repos SHALL also give the number of ready global tasks, when there are any, and SHALL be printed when only those exist.

#### Scenario: Only global work
- **WHEN** a person runs `factory next` in `shop`, no other repo has a ready task, and one task labelled `global` is ready
- **THEN** next ends by saying 1 global task is ready and names `--all`
