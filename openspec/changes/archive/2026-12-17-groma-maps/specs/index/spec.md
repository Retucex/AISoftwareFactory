## ADDED Requirements

### Requirement: Map health reported
For each registered repo whose map it can read, index SHALL warn when the repo has no map and when the map lists a scanner at a version other than the lockfile's. These SHALL be warnings only, even with `--check`, and each SHALL name `factory map <repo>` as the fix.

#### Scenario: No map
- **WHEN** a repo is registered and has no map
- **THEN** index warns and names `factory map <repo>`

#### Scenario: Scanner off the pin
- **WHEN** a repo's map lists `@groma/scanner-csharp` at a version other than the lockfile's
- **THEN** index warns, names `factory map <repo>`, and `factory index --check` still passes

#### Scenario: Workspace's own map
- **WHEN** the workspace has a map at its root that lists a scanner off the lockfile's version
- **THEN** index warns and names `factory map .`; a workspace with no map of its own gets no warning
