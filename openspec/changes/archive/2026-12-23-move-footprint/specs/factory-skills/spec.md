## ADDED Requirements

### Requirement: Footprint moved with the team's agreement
The skill `/factory-footprint` SHALL ask who else works in the repo and SHALL run `factory footprint` only after a clear yes from someone who can speak for them, whether files enter or leave. It SHALL be user-only, and SHALL tell the person what to review and which command finishes the move.

#### Scenario: Team not asked
- **WHEN** a person types `/factory-footprint api full` and says that others work in the repo and have not been asked
- **THEN** the skill runs no move and says whose agreement is missing

#### Scenario: Solo repo
- **WHEN** nobody else works in the repo and the person agrees to the move
- **THEN** the skill runs `factory footprint`, and names the branch to review
