## ADDED Requirements

### Requirement: Factory skills checked
Doctor SHALL report, after an adapter has been set up, factory skills missing from or older than the release, and each fork the lockfile lists whose deny rule is missing from the settings.

#### Scenario: Deny rule missing
- **WHEN** the lockfile lists `to-tickets` as forked and the settings have no `Skill(mattpocock-skills:to-tickets)` deny rule
- **THEN** doctor reports it and names `factory adapter claude-code` as the fix

### Requirement: Outside installs reported
Doctor SHALL report an upstream skills plugin installed outside the factory as information only, and SHALL NOT remove it or offer to.

#### Scenario: Official marketplace copy
- **WHEN** `mattpocock-skills` is also installed from another marketplace
- **THEN** doctor names it as installed outside the factory and changes nothing
