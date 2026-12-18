# install Specification

## Purpose

Put the toolkit's pinned tools on a machine without global installs, so each workspace runs the release it names (docs/distribution.md §2).

Code: `groma:installcommand`, `groma:release`.

## Requirements

### Requirement: Bootstrap checks the downloaded binary
The bootstrap SHALL download the factory binary that `factory.lock.yml` names for the machine's platform and SHALL refuse it unless its sha256 matches the lockfile.

#### Scenario: Hash mismatch
- **WHEN** the downloaded binary's sha256 differs from the lockfile's
- **THEN** the bootstrap stops with an error and installs nothing

### Requirement: Per-user release folder
`factory install` SHALL install the pinned tools (`factory`, `backlog`, `openspec`, `groma`), the pinned skills repos and a copy of the toolkit into `${XDG_DATA_HOME:-~/.local/share}/factory/<version>/` (or `FACTORY_HOME`), and SHALL NOT install anything globally.

#### Scenario: Fresh install
- **WHEN** a person runs `factory install` on a machine with no release
- **THEN** `<version>/bin/` holds links to the pinned tools, `npm/` the packages installed with `npm ci` from the toolkit's lockfile, `skills/` each skills repo at its pinned sha, and `toolkit/` the lockfile, binary, docs and templates

#### Scenario: Run again
- **WHEN** `factory install` runs on a release that is already at its pins
- **THEN** it skips what is already installed and changes nothing

### Requirement: Optional tools stay off PATH on request
`factory install --skip-optional` SHALL leave optional tools (groma) off `bin/` while still installing the required tools' own optional dependencies.

#### Scenario: Skip optional
- **WHEN** a person runs `factory install --skip-optional`
- **THEN** `bin/` has no `groma` link and `backlog` still runs

### Requirement: Local build stands in
A binary whose sha256 is not the lockfile's SHALL be installed and marked as a local build.

#### Scenario: Checkout build
- **WHEN** a person runs `dotnet publish tools/factory/Factory.Cli` then `tools/factory/factory install`
- **THEN** the release holds that binary and `doctor` reports it as a local build

### Requirement: Shell environment
`factory env` SHALL print the lines that put the release's `bin/` on `PATH`, for POSIX shells by default and for PowerShell with `--shell pwsh`.

#### Scenario: Profile line
- **WHEN** a shell runs `eval "$(factory env)"`
- **THEN** `backlog`, `openspec` and `factory` resolve to the release's `bin/`

### Requirement: Factory skills copied into the release
`factory install` SHALL copy the toolkit's `skills/` folder into the release's `toolkit/skills/`, replacing the previous copy, with no lockfile pin of its own.

#### Scenario: Fixture skill in the release
- **WHEN** the toolkit's `skills/` holds `factory-hello/SKILL.md` and a person runs `factory install`
- **THEN** the release's `toolkit/skills/` holds the same file
