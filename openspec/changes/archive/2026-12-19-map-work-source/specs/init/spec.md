## ADDED Requirements

### Requirement: Changed files recorded on the task
The workspace `CLAUDE.md` SHALL tell agents, while working a task in a repo whose map lists the `backlog` work source, to record each file they change on the task with `backlog task edit <id> --modified-file <path>`, keeping the entries already there, so the task appears on the map beside the components it touches.

#### Scenario: Agent changes a file
- **WHEN** an agent working TASK-12 in the workspace's own map changes `src/cli/Program.cs`
- **THEN** TASK-12's modified files list `src/cli/Program.cs`, and the map pins TASK-12 to the component that owns it
