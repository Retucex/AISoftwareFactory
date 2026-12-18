## ADDED Requirements

### Requirement: Lasting rules kept in files
The workspace `CLAUDE.md` that init writes SHALL tell the agent that a rule or preference the person gives that later sessions need goes in a file the workspace carries (its `CLAUDE.md`, a repo doc, a decision), not only in chat or in the agent's own memory. It MAY let the agent keep personal or machine-local facts in memory.

#### Scenario: Feedback given in a session
- **WHEN** the person tells the agent "always update the user guide when usage changes"
- **THEN** the agent writes the rule into the workspace's `CLAUDE.md` or the relevant doc, not only into its memory
