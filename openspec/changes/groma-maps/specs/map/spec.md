## ADDED Requirements

### Requirement: Map set up, pinned and rescanned
`factory map <repo>` SHALL set up a registered repo's map where register would, when it has none; SHALL set each scanner the map lists to the lockfile's version; SHALL rescan the map; and SHALL then set back any scanner the scan moved off the lockfile's version, saying so. With no repo it SHALL do this for every registered repo whose checkout it can find, and name the ones it skipped.

#### Scenario: Refresh after a slice
- **WHEN** a slice that adds a project to a registered repo has merged and a person runs `factory map <repo>`
- **THEN** the map has the new project's elements

#### Scenario: Scanner off the pin
- **WHEN** a map lists a scanner at a version other than the lockfile's
- **THEN** `factory map` sets it to the lockfile's version before scanning

#### Scenario: Scanner moved by the scan
- **WHEN** `groma scan` rewrites a scanner in the map to a version other than the lockfile's
- **THEN** `factory map` sets it back to the lockfile's version and names it in its output

#### Scenario: Repo not checked out
- **WHEN** a registered repo's checkout is not on this machine
- **THEN** `factory map` with no repo skips it, names it, and exits zero

#### Scenario: groma missing
- **WHEN** groma is not installed
- **THEN** `factory map` says so and exits non-zero
