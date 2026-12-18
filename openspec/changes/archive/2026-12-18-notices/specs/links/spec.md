## ADDED Requirements

### Requirement: A notice's end condition is a link
`factory links` SHALL link a notice to the task or change its `until:` names, both ways.

#### Scenario: Task with a notice
- **WHEN** a person runs `factory links TASK-41` and a notice has `until: TASK-41`
- **THEN** the notice is among its links, with its effective status

#### Scenario: Notice
- **WHEN** a person runs `factory links notices/linux-only`
- **THEN** TASK-41 is among its links
