## ADDED Requirements

### Requirement: Open command of a proposed spec
The open command of a proposed spec SHALL be the one that shows the change that adds it, since OpenSpec shows no spec that is not living yet.

#### Scenario: Link from the change
- **WHEN** `factory links change:stream-deck` lists the proposed spec `deck-audio`
- **THEN** its open command is `openspec show stream-deck --type change`, with the store when there is one
