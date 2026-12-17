## ADDED Requirements

### Requirement: Backlog.md work source where the board shares the repo
`factory map` and `factory register` SHALL add groma's bundled `backlog` work source (`groma plugin add backlog`) when they set up the workspace's own map or the map of a repo at footprint `full`, and `factory map` SHALL add it, saying so, when it refreshes such a map that lacks it. They SHALL add no work source to the map of a repo at footprint `none` or `specs`, whose board is in the workspace.

#### Scenario: Workspace map set up
- **WHEN** a person runs `factory map .` at the root of a workspace that holds code
- **THEN** the map's `config.json` lists the `backlog` work source

#### Scenario: Existing map without the work source
- **WHEN** a repo at footprint `full` has a map whose `config.json` lists no work source, and a person runs `factory map <repo>`
- **THEN** the map lists the `backlog` work source and the output says it was added

#### Scenario: Board in the workspace
- **WHEN** a person registers a repo at footprint `none` or `specs`
- **THEN** its map lists no work source
