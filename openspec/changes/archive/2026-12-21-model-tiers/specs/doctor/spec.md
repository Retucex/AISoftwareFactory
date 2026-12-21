## ADDED Requirements

### Requirement: Model tiers checked
Once the Claude Code adapter is set up, doctor SHALL warn when a definition in the release does not have the model its tier maps to, naming `factory adapter claude-code` as the fix, and SHALL fail when the default workspace's `tiers:` cannot be used. It SHALL change no definition.

#### Scenario: Override changed since
- **WHEN** a person changes `tiers:` in `factory.yml` after running the adapter and a definition uses that tier
- **THEN** doctor warns, names the adapter command, and does not fail on it
