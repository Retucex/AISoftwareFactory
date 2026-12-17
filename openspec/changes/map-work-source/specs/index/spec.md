## ADDED Requirements

### Requirement: Missing work source reported
For the workspace's own map and the map of each repo at footprint `full` it can read, index SHALL warn when the map lists no work source, naming `groma plugin add backlog` in the map's repo as the fix. It SHALL be a warning only, even with `--check`, and maps of repos at `none` or `specs` SHALL get no such warning.

#### Scenario: Workspace map without the work source
- **WHEN** the workspace's own map lists no work source
- **THEN** index warns, names `groma plugin add backlog`, and `factory index --check` still passes

#### Scenario: Board in the workspace
- **WHEN** a repo at footprint `specs` has a map with no work source
- **THEN** index gives no work-source warning for it
