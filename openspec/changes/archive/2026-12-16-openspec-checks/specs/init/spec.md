## ADDED Requirements

### Requirement: Fast-lane test in the workspace instructions
The workspace `CLAUDE.md` that init writes SHALL tell the agent, before building a task, to apply the fast-lane test: a task that changes a requirement and carries no OpenSpec change-name label SHALL NOT be built until a change exists or the person answers a `Q:` comment on it.

#### Scenario: Requirement change with no change
- **WHEN** an agent is asked to build a task that adds a command option and the task has no change-name label
- **THEN** the agent comments a `Q:` on the task, adds `needs-info`, and does not build it

#### Scenario: Fast lane
- **WHEN** the task fixes behaviour the spec already describes
- **THEN** the agent builds it with no change
