# map Specification

## Purpose

`factory map` keeps groma architecture maps current: a registered repo's map, and the workspace's own map when the workspace holds code. It sets a map up where none exists, holds its scanners at the lockfile's versions, and rescans it.

Code: `groma:mapcommand`, `groma:gromamap`, `groma:maphealth`.

## Requirements

### Requirement: Map set up, pinned and rescanned
`factory map <repo>` SHALL set up a registered repo's map where register would, when it has none; SHALL set each scanner the map lists to the lockfile's version; SHALL rescan the map; and SHALL then set back any scanner the scan moved off the lockfile's version, saying so.

#### Scenario: Refresh after a slice
- **WHEN** a slice that adds a project to a registered repo has merged and a person runs `factory map <repo>`
- **THEN** the map has the new project's elements

#### Scenario: Scanner off the pin
- **WHEN** a map lists a scanner at a version other than the lockfile's
- **THEN** `factory map` sets it to the lockfile's version before scanning

#### Scenario: Automatic updates turned back on
- **WHEN** a map's `config.json` has `automaticUpdates` true or unset
- **THEN** `factory map` sets it to `false` before scanning (decision-15) and says so

#### Scenario: Scanner moved by the scan
- **WHEN** `groma scan` rewrites a scanner in the map to a version other than the lockfile's
- **THEN** `factory map` sets it back to the lockfile's version and names it in its output

#### Scenario: groma missing
- **WHEN** groma is not installed
- **THEN** `factory map` says so and exits non-zero

### Requirement: Repo found by name or checkout
`factory map` SHALL take a repo's id or the path of its checkout. A path SHALL find the workspace that registered the repo by its origin and record the checkout on this machine. With no repo it SHALL map every registered repo whose checkout this machine has recorded (register records it too), and name the ones it skipped.

#### Scenario: Checkout given by path
- **WHEN** a person runs `factory map .` inside a registered repo's checkout that this machine has not recorded
- **THEN** the map is refreshed, and later `factory map <repo>` finds the checkout

#### Scenario: Repo not checked out
- **WHEN** a registered repo's checkout is not on this machine
- **THEN** `factory map` with no repo skips it, names it, and exits zero

### Requirement: Workspace's own map
`factory map` given the workspace's root as its path SHALL set up the workspace's own map in `groma/` at the root, as for a repo, when `groma scanner discover` recommends at least one scanner (decision-16), and SHALL remove the `AGENTS.md` block `groma init` writes. When no scanner is recommended it SHALL say the workspace has no code groma can scan, write nothing and exit zero. `factory map` with no repo SHALL also rescan the workspace's map when it has one.

#### Scenario: Workspace with code
- **WHEN** a person runs `factory map .` at the root of a workspace that holds a C# project
- **THEN** `groma/` at the root holds a scanned map, its scanners at the lockfile's versions and `automaticUpdates` false

#### Scenario: Workspace without code
- **WHEN** a person runs `factory map .` at the root of a workspace that holds only knowledge, backlog and specs
- **THEN** `factory map` says the workspace has no code groma can scan, and the workspace is unchanged
