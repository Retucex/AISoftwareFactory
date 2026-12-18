## ADDED Requirements

### Requirement: Factory skills copied into the release
`factory install` SHALL copy the toolkit's `skills/` folder into the release's `toolkit/skills/`, replacing the previous copy, with no lockfile pin of its own.

#### Scenario: Fixture skill in the release
- **WHEN** the toolkit's `skills/` holds `factory-hello/SKILL.md` and a person runs `factory install`
- **THEN** the release's `toolkit/skills/` holds the same file
