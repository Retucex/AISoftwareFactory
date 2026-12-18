## ADDED Requirements

### Requirement: Task template in the workspace instructions
The workspace `CLAUDE.md` that init writes SHALL tell the agent that every task it creates has a description that gives the need and at least one acceptance criterion a reviewer can check, and SHALL point to the toolkit's `templates/task.md` for how to write them.

#### Scenario: Fast-lane task in a workspace
- **WHEN** a person asks an agent in the workspace to add a task
- **THEN** the task it creates has a description and at least one acceptance criterion, written as the template says
