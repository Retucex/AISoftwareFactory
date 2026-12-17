## ADDED Requirements

### Requirement: Link review in the workspace instructions
The workspace `CLAUDE.md` that init writes SHALL tell the agent, when asked to review links, to run `factory index --review --json` and, for each candidate, to read the items involved and then add the missing link, record a `no change:` bullet, settle the guess, or leave it and say why.

#### Scenario: Asked to review links
- **WHEN** a person asks the agent to review links
- **THEN** the agent runs `factory index --review --json`, works through each candidate, and reports what it changed and what it left
