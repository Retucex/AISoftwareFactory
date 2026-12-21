## MODIFIED Requirements

### Requirement: Shell environment
`factory env` SHALL print the lines that put the release's `bin/` on `PATH`, for POSIX shells by default and for PowerShell with `--shell pwsh`. When the release folder is missing it SHALL print nothing on stdout, name the missing version and the install command on stderr, and exit non-zero.

#### Scenario: Profile line
- **WHEN** a shell runs `eval "$(factory env)"`
- **THEN** `backlog`, `openspec` and `factory` resolve to the release's `bin/`

#### Scenario: Release not installed
- **WHEN** a person runs `factory env` from a toolkit whose version is not installed
- **THEN** stdout is empty, stderr names the version and the install command, and the exit code is not 0

## ADDED Requirements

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
