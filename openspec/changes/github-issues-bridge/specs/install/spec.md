## ADDED Requirements

### Requirement: Bridges copied into the release
`factory install` SHALL copy the toolkit's `bridges/` folder into the release's `toolkit/bridges/`, replacing the previous copy, so `factory path bridges/<tool>/read.mjs` names a file outside a checkout too.

#### Scenario: Bridge in the release
- **WHEN** a person runs `factory install`
- **THEN** the release's `toolkit/bridges/github/read.mjs` is the toolkit's
