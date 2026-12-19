## ADDED Requirements

### Requirement: Decisions in the domain doc
The `domain.md` that register writes SHALL say where the repo's decisions are read and where new ones are recorded: at `full`, the Backlog.md board in the repo; at `none` and `specs`, the board of the workspace. At `full` it SHALL name `backlog decision list --plain` and SHALL NOT mention `docs/adr/`.

#### Scenario: Footprint full
- **WHEN** a person registers a repo at `full`
- **THEN** its `docs/agents/domain.md` names `backlog decision list --plain` for reading decisions, sends new ones to the repo's board, and does not mention `docs/adr/`

#### Scenario: Footprint specs
- **WHEN** a person registers a repo at `specs`
- **THEN** its `docs/agents/domain.md` sends new decisions to the workspace's board, and names no path of this machine
