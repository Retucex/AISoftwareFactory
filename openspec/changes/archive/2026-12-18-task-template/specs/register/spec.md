## ADDED Requirements

### Requirement: Task template in the tracker doc
The Backlog.md tracker doc that register writes SHALL point to the toolkit's `templates/task.md` for what a task holds, and SHALL keep a create command that works without the toolkit.

#### Scenario: Teammate without the factory
- **WHEN** a teammate with no factory installed reads the tracker doc of a repo at footprint `full`
- **THEN** its create command is enough to create a task on the board
