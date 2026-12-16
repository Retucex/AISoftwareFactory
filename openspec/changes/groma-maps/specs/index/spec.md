## ADDED Requirements

### Requirement: Map health reported
For each registered repo whose map it can read, index SHALL warn when the repo has no map, when the map lists a scanner at a version other than the lockfile's, and when the map was last scanned before the repo's last commit. These SHALL be warnings only, even with `--check`, and each SHALL name `factory map <repo>` as the fix.

#### Scenario: No map
- **WHEN** a repo is registered and has no map
- **THEN** index warns and names `factory map <repo>`

#### Scenario: Stale map
- **WHEN** the repo has commits newer than its map's last scan
- **THEN** index warns that the map is stale, and `factory index --check` still passes
