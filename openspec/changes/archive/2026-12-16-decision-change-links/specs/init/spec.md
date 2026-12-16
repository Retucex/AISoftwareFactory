## ADDED Requirements

### Requirement: Decision and change links in the workspace instructions
The workspace `CLAUDE.md` that init writes SHALL tell the agent to open a proposal's What Changes section with a `Decisions:` line naming the decisions the change builds (or `none`), and to add `change:<name>` to the Related list of each decision a change builds.

#### Scenario: Promoting an idea that a decision shaped
- **WHEN** an agent writes the proposal for a change that builds decision-14
- **THEN** the proposal's What Changes opens with `Decisions: decision-14`, and decision-14's Related list names the change
