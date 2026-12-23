## ADDED Requirements

### Requirement: Missing hook reported
Once an adapter is set up, doctor SHALL warn when a hook this release's adapter writes is not in that AI tool's settings, naming the `factory adapter` command that adds it.

#### Scenario: Hooks from an older release
- **WHEN** the Claude Code settings hold the hooks of a release that had no repo list hook
- **THEN** doctor warns that it is missing and names `factory adapter claude-code`

#### Scenario: Adapter not set up
- **WHEN** no adapter has been set up for an AI tool
- **THEN** doctor reports no missing hook for it
