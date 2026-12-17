## ADDED Requirements

### Requirement: Maps in the workspace instructions
The workspace `CLAUDE.md` SHALL tell agents to query a registered repo's architecture with `groma view <id> --plain` before reading its code wholesale, to name the elements a task touches as `groma:` references, to link the elements an OpenSpec `design.md` changes, and to run `factory map <repo>` after a slice that changes the repo's structure merges.

#### Scenario: Agent plans a slice
- **WHEN** an agent plans a slice in a repo that has a map
- **THEN** it reads the map through `groma view --plain` and names the elements in the task's references
