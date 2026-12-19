## ADDED Requirements

### Requirement: Workspace instructions name no release
The workspace `CLAUDE.md` that init writes SHALL name the toolkit's docs and templates through `factory path`, and SHALL hold neither a release's folder nor the toolkit version.

#### Scenario: Upgrade
- **WHEN** a workspace moves to a newer toolkit whose `CLAUDE.md` template is the same
- **THEN** `factory refresh` reports its `CLAUDE.md` as current

#### Scenario: Agent needs a toolkit doc
- **WHEN** an agent is about to move work between stages
- **THEN** it runs `factory path docs/workflow.md` and reads the file it prints
