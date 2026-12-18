## ADDED Requirements

### Requirement: Start points
The workspace `CLAUDE.md` that init writes SHALL tell the agent where to start for what it is given: nothing or `continue` (`factory next`), a task (`backlog task view`), a change (`factory links change:<name>`), a decision or knowledge doc (`factory links`), a topic with no item (`knowledge/index.md`, `backlog search`), and a registered repo's code (`groma view <id> --plain`).

#### Scenario: Given a change
- **WHEN** the person says "finish the search change"
- **THEN** the agent's first call is `factory links change:search`, not a listing of `openspec/changes/`
