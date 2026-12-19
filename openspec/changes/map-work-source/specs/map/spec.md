## ADDED Requirements

### Requirement: Backlog.md work source where the board shares the repo
`factory map` and `factory register` SHALL add groma's bundled `backlog` work source (`groma plugin add backlog`) when they set up the workspace's own map or the map of a repo at footprint `full`. They SHALL add no work source to the map of a repo at footprint `none` or `specs`, whose board is in the workspace. A refresh SHALL NOT add or remove a work source, so a team that removed it keeps it removed.

#### Scenario: Workspace map set up
- **WHEN** a person runs `factory map .` at the root of a workspace that holds code
- **THEN** the map's `config.json` lists the `backlog` work source

#### Scenario: Work source removed by the team
- **WHEN** a repo at footprint `full` has a map whose `config.json` lists no work source, and a person runs `factory map <repo>`
- **THEN** the map still lists no work source

#### Scenario: Board in the workspace
- **WHEN** a person registers a repo at footprint `none` or `specs`
- **THEN** its map lists no work source

### Requirement: groma finds the release's tools
`factory map` and `factory register` SHALL run groma with the release's own tools first on its PATH, because groma installs the latest Backlog.md globally when it finds no `backlog`.

#### Scenario: No backlog on the caller's PATH
- **WHEN** a person whose shell has no `backlog` on PATH runs `factory map .` at the root of a workspace that holds code
- **THEN** the map lists the work source at the release's pinned Backlog.md version, and nothing is installed globally
