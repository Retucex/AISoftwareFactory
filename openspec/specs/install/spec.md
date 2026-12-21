# install Specification

## Purpose

Put the toolkit's pinned tools on a machine without global installs, so each workspace runs the release it names (docs/distribution.md §2).

Code: `groma:installcommand`, `groma:release`, `groma:launcher`, `groma:pathcommand`.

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
`factory env` SHALL print the lines that put the release's `bin/` on `PATH`, for POSIX shells by default and for PowerShell with `--shell pwsh`. When the release folder is missing it SHALL print nothing on stdout, name the missing version and the install command on stderr, and exit non-zero.

#### Scenario: Profile line
- **WHEN** a shell runs `eval "$(factory env)"`
- **THEN** `backlog`, `openspec` and `factory` resolve to the release's `bin/`

#### Scenario: Release not installed
- **WHEN** a person runs `factory env` from a toolkit whose version is not installed
- **THEN** stdout is empty, stderr names the version and the install command, and the exit code is not 0

### Requirement: Factory skills copied into the release
`factory install` SHALL copy the toolkit's `skills/` folder into the release's `toolkit/skills/`, replacing the previous copy, with no lockfile pin of its own.

#### Scenario: Fixture skill in the release
- **WHEN** the toolkit's `skills/` holds `factory-hello/SKILL.md` and a person runs `factory install`
- **THEN** the release's `toolkit/skills/` holds the same file

### Requirement: Launcher written
`factory install` SHALL write the launcher to `~/.local/bin/factory` (on Windows `~/.local/bin/factory.exe`, a copy of the release's binary) and SHALL bring an older launcher up to date. It SHALL leave any other file or link at that path as it is and say so. When `~/.local/bin` is not on `PATH`, install SHALL print the line that adds it, for PowerShell on Windows.

#### Scenario: Fresh install
- **WHEN** a person runs `factory install` and there is no launcher
- **THEN** the launcher is there, runnable, and install says it wrote it

#### Scenario: Someone else's factory
- **WHEN** the launcher's path holds another program, or a link
- **THEN** install leaves it unchanged, warns, and still succeeds

#### Scenario: Older release installed again
- **WHEN** the launcher on the machine is newer than the one this release holds
- **THEN** install leaves it

#### Scenario: Windows
- **WHEN** a person runs `factory install` on Windows and `~/.local/bin` is not on `PATH`
- **THEN** `~/.local/bin/factory.exe` is there and install prints the PowerShell line that adds the folder to the user's `PATH`

### Requirement: Launcher picks the release
The launcher SHALL run the `factory` of the release that the nearest `factory.yml`, in the current folder or above, names as `toolkit:`, passing every argument and returning its exit code. With no such file it SHALL run the newest installed release, comparing versions by number. When the named release is not installed it SHALL run nothing, SHALL print how to install that version, and SHALL exit non-zero. The Windows launcher SHALL choose as the script does.

#### Scenario: In a workspace
- **WHEN** releases 0.5.0 and 0.10.0 are installed and a person runs `factory version` in a subfolder of a workspace whose `factory.yml` says `toolkit: 0.5.0`
- **THEN** release 0.5.0 runs

#### Scenario: Elsewhere
- **WHEN** the same person runs `factory version` in a folder with no `factory.yml` above
- **THEN** release 0.10.0 runs

#### Scenario: Version not installed
- **WHEN** `factory.yml` names 0.11.0 and it is not installed
- **THEN** the launcher prints the commands that install 0.11.0 and exits non-zero

#### Scenario: Exit code on Windows
- **WHEN** the Windows launcher runs a release whose `factory` exits 3
- **THEN** the launcher exits 3

### Requirement: Toolkit files by path
`factory path <file>` SHALL print the absolute path of that file or folder in the toolkit that runs, and `factory path` the toolkit's folder. It SHALL fail when the toolkit has no such file.

#### Scenario: A toolkit doc
- **WHEN** an agent runs `factory path docs/workflow.md`
- **THEN** it prints the path of the running release's `docs/workflow.md`

### Requirement: A missing tool names its fix
A command that needs `backlog` or `openspec` and finds it neither on `PATH` nor in the release SHALL name the fix: when the release folder is missing, the toolkit version and an install command that works as printed, by full path; when the release is there without the tool, that tool and the same command. `view`, `links` and `relink` SHALL fail with it; `index` SHALL give it as a warning and finish its other checks. A command SHALL NOT need `factory env` to find a tool the release holds.

#### Scenario: Release not installed
- **WHEN** a person runs `tools/factory/factory links TASK-1` in a checkout whose version is not installed, in a shell with no `backlog` on `PATH`
- **THEN** it fails naming that version and `<checkout>/tools/factory/factory install`

#### Scenario: One tool missing
- **WHEN** the release is installed but its `bin/` has no `openspec`
- **THEN** the message names `openspec` and the install command that repairs the release

#### Scenario: No env line
- **WHEN** the release is installed and the shell has not run `factory env`
- **THEN** `factory links` finds `backlog` in the release and works
